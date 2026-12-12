using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Shared.Enums;
using ClassIsland.Shared.Models.Profile;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HWWCIP;

public sealed class ScheduleBridgeService : IHostedService, IDisposable
{
    public const int Port = 32188;
    public const string PluginId = "HWWCIP";
    public const string PluginVersion = "1.0.0";

    private readonly ILessonsService _lessonsService;
    private readonly IProfileService _profileService;
    private readonly ILogger<ScheduleBridgeService> _logger;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _acceptTask;

    public ScheduleBridgeService(
        ILessonsService lessonsService,
        IProfileService profileService,
        ILogger<ScheduleBridgeService> logger)
    {
        _lessonsService = lessonsService;
        _profileService = profileService;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _listener = new TcpListener(IPAddress.Loopback, Port);
            _listener.Start();
            _acceptTask = Task.Run(() => AcceptLoopAsync(_cts.Token), CancellationToken.None);
            _logger.LogInformation("HWWCIP 日程桥接已启动：http://127.0.0.1:{Port}/v1/schedule", Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HWWCIP 日程桥接启动失败，端口 {Port} 可能被占用。", Port);
        }

        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            _cts?.Cancel();
            _listener?.Stop();
            if (_acceptTask is not null)
            {
                await _acceptTask.WaitAsync(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
        catch
        {
            // 应用退出时无需因桥接停止失败中断关闭流程。
        }
        finally
        {
            _listener = null;
            _cts?.Dispose();
            _cts = null;
            _acceptTask = null;
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _cts?.Dispose();
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _listener is not null)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken);
                _ = HandleClientAsync(client, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "HWWCIP 接受连接失败。");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        using (var stream = client.GetStream())
        using (var reader = new StreamReader(
                   stream,
                   Encoding.UTF8,
                   detectEncodingFromByteOrderMarks: false,
                   bufferSize: 1024,
                   leaveOpen: true))
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));

                var requestLine = await reader.ReadLineAsync(timeout.Token);
                if (string.IsNullOrWhiteSpace(requestLine))
                {
                    return;
                }

                string? headerLine;
                do
                {
                    headerLine = await reader.ReadLineAsync(timeout.Token);
                } while (!string.IsNullOrEmpty(headerLine));

                var parts = requestLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
                var method = parts.Length > 0 ? parts[0] : string.Empty;
                var path = parts.Length > 1 ? parts[1].Split('?')[0] : string.Empty;

                if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                {
                    await WriteResponseAsync(stream, 405, """{"ok":false,"error":"method_not_allowed"}""", timeout.Token);
                    return;
                }

                if (path is not ("/v1/schedule" or "/v1/status" or "/v1/ping"))
                {
                    await WriteResponseAsync(stream, 404, """{"ok":false,"error":"not_found"}""", timeout.Token);
                    return;
                }

                var json = await Dispatcher.UIThread.InvokeAsync(BuildPayloadJson);
                await WriteResponseAsync(stream, 200, json, timeout.Token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "HWWCIP 处理请求失败。");
            }
        }
    }

    private string BuildPayloadJson()
    {
        var now = DateTime.Now;
        var nowTime = now.TimeOfDay;
        var state = _lessonsService.CurrentState;
        var currentItem = _lessonsService.CurrentTimeLayoutItem;
        var classPlan = _lessonsService.CurrentClassPlan;
        var subjects = _profileService.Profile.Subjects;

        var current = BuildCurrent(nowTime, state, currentItem, _lessonsService.CurrentSubject);
        var (next, today) = BuildTodayAndNext(nowTime, classPlan, subjects);

        var payload = new
        {
            schemaVersion = 1,
            ok = true,
            plugin = PluginId,
            pluginVersion = PluginVersion,
            serverTime = now.ToString("O"),
            classPlanName = classPlan?.Name ?? string.Empty,
            isClassPlanEnabled = _lessonsService.IsClassPlanEnabled,
            isLessonConfirmed = _lessonsService.IsLessonConfirmed,
            state = state.ToString(),
            stateText = StateText(state),
            current,
            next,
            today
        };

        return JsonSerializer.Serialize(payload);
    }

    private static object? BuildCurrent(
        TimeSpan now,
        TimeState state,
        TimeLayoutItem item,
        Subject? subject)
    {
        if (item == TimeLayoutItem.Empty || item.EndTime <= TimeSpan.Zero)
        {
            return null;
        }

        var isBreak = state == TimeState.Breaking || item.TimeType == 1;
        var name = isBreak ? item.BreakNameText : subject?.Name;
        return new
        {
            name = string.IsNullOrWhiteSpace(name) ? "未设置" : name,
            teacher = isBreak ? string.Empty : subject?.TeacherName ?? string.Empty,
            type = isBreak ? "break" : "class",
            start = item.StartTime.ToString(@"hh\:mm"),
            end = item.EndTime.ToString(@"hh\:mm"),
            remainingSeconds = Math.Max(0, (int)Math.Ceiling((item.EndTime - now).TotalSeconds))
        };
    }

    private static (object? Next, List<object> Today) BuildTodayAndNext(
        TimeSpan now,
        ClassPlan? classPlan,
        IReadOnlyDictionary<Guid, Subject> subjects)
    {
        var classes = new List<(int StartSeconds, object Entry, int EndSeconds)>();
        if (classPlan is not null)
        {
            foreach (var classInfo in classPlan.Classes.Where(info => info.IsEnabled))
            {
                var item = classInfo.CurrentTimeLayoutItem;
                if (item == TimeLayoutItem.Empty || item.EndTime <= TimeSpan.Zero)
                {
                    continue;
                }

                var subject = subjects.TryGetValue(classInfo.SubjectId, out var found)
                    ? found
                    : Subject.Fallback;
                var entry = new
                {
                    name = string.IsNullOrWhiteSpace(subject.Name) ? "未设置" : subject.Name,
                    teacher = subject.TeacherName ?? string.Empty,
                    type = "class",
                    start = item.StartTime.ToString(@"hh\:mm"),
                    end = item.EndTime.ToString(@"hh\:mm")
                };
                classes.Add((
                    (int)item.StartTime.TotalSeconds,
                    entry,
                    (int)item.EndTime.TotalSeconds));
            }
        }

        var ordered = classes.OrderBy(item => item.StartSeconds).ToList();
        var nextClass = ordered.FirstOrDefault(item => item.StartSeconds > now.TotalSeconds);
        object? next = null;
        if (nextClass.Entry is not null)
        {
            next = nextClass.Entry;
        }

        return (next, ordered.Select(item => item.Entry).ToList());
    }

    private static string StateText(TimeState state) => state switch
    {
        TimeState.OnClass => "上课",
        TimeState.Breaking => "课间",
        TimeState.AfterSchool => "放学",
        TimeState.PrepareOnClass => "准备上课",
        _ => "无日程"
    };

    private static async Task WriteResponseAsync(
        NetworkStream stream,
        int statusCode,
        string body,
        CancellationToken cancellationToken)
    {
        var reason = statusCode switch
        {
            200 => "OK",
            404 => "Not Found",
            405 => "Method Not Allowed",
            _ => "Error"
        };
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        var header = $"HTTP/1.1 {statusCode} {reason}\r\n" +
                     "Content-Type: application/json; charset=utf-8\r\n" +
                     $"Content-Length: {bodyBytes.Length}\r\n" +
                     "Cache-Control: no-store\r\n" +
                     "Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(header), cancellationToken);
        await stream.WriteAsync(bodyBytes, cancellationToken);
    }
}
