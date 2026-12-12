using System.Reflection;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Shared;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HWWCIP;

public sealed class NotificationExamModeService : IHostedService, IDisposable
{
    private readonly HwwcipSettingsService _settings;
    private readonly HehExamStateService _examState;
    private readonly ILogger<NotificationExamModeService> _logger;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    private bool _suppressionActive;
    private bool _capturedOriginal;
    private bool _originalNotificationEnabled;

    public NotificationExamModeService(
        HwwcipSettingsService settings,
        HehExamStateService examState,
        ILogger<NotificationExamModeService> logger)
    {
        _settings = settings;
        _examState = examState;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => RunAsync(_cts.Token));
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        if (_loopTask is not null)
        {
            try
            {
                await _loopTask.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        await Dispatcher.UIThread.InvokeAsync(() => ApplySuppression(false));
    }

    public void Dispose()
    {
        _cts?.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var examState = _examState.Current?.State;
                var shouldSuppress = _settings.ExamModeEnabled &&
                                     (string.Equals(examState, "Ongoing", StringComparison.Ordinal) ||
                                      string.Equals(examState, "Between", StringComparison.Ordinal));
                if (shouldSuppress)
                {
                    // 持续施加，防止考试期间有人重新打开 ClassIsland 的提醒总开关。
                    await Dispatcher.UIThread.InvokeAsync(() => ApplySuppression(true));
                }
                else if (_suppressionActive)
                {
                    await Dispatcher.UIThread.InvokeAsync(() => ApplySuppression(false));
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "HWWCIP 考试模式提醒接管状态更新失败。");
            }

            try
            {
                await Task.Delay(500, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void ApplySuppression(bool suppress)
    {
        _suppressionActive = suppress;

        var settings = GetClassIslandSettings();
        if (settings is null)
        {
            return;
        }

        var property = settings.GetType().GetProperty("IsNotificationEnabled",
            BindingFlags.Instance | BindingFlags.Public);
        if (property is null)
        {
            return;
        }

        if (suppress)
        {
            if (!_capturedOriginal)
            {
                _originalNotificationEnabled = (bool)(property.GetValue(settings) ?? true);
                _capturedOriginal = true;
            }

            if (_originalNotificationEnabled && property.GetValue(settings) is true)
            {
                property.SetValue(settings, false);
                CancelCurrentNotifications();
                _logger.LogInformation("HWWCIP 考试模式：正在考试，已临时关闭 ClassIsland 全部提醒。");
            }
        }
        else if (_capturedOriginal)
        {
            if (_originalNotificationEnabled && property.GetValue(settings) is false)
            {
                property.SetValue(settings, true);
                _logger.LogInformation("HWWCIP 考试模式：当前不在考试中，已恢复 ClassIsland 提醒。");
            }

            _capturedOriginal = false;
        }
    }

    private static object? GetClassIslandSettings()
    {
        var type = Type.GetType("ClassIsland.Services.SettingsService, ClassIsland");
        if (type is null)
        {
            type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("ClassIsland.Services.SettingsService"))
                .FirstOrDefault(candidate => candidate is not null);
        }

        if (type is null || IAppHost.Host is null)
        {
            return null;
        }

        var settingsService = IAppHost.Host.Services.GetService(type);
        return settingsService?.GetType()
            .GetProperty("Settings", BindingFlags.Instance | BindingFlags.Public)
            ?.GetValue(settingsService);
    }

    private static void CancelCurrentNotifications()
    {
        var host = IAppHost.TryGetService<INotificationHostService>();
        var method = host?.GetType().GetMethod("CancelAllNotifications",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        method?.Invoke(host, null);
    }
}
