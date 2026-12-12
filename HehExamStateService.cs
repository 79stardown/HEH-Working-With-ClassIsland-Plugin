using System.Text.Json;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HWWCIP;

public sealed class HehExamState
{
    public string State { get; set; } = "None";
    public string Subject { get; set; } = string.Empty;
    public string Start { get; set; } = string.Empty;
    public string End { get; set; } = string.Empty;
    public string NextSubject { get; set; } = string.Empty;
    public string NextStart { get; set; } = string.Empty;
    public string NextEnd { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string DayName { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;
}

public sealed class HehExamStateService : IHostedService, IDisposable
{
    public const string ExamStartedEvent = "ExamStarted";
    public const string ExamCollectedEvent = "ExamCollected";

    public static string StateFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HuanYueExamHelper",
        "classisland-exam-state.json");

    private readonly IRulesetService _rulesetService;
    private readonly ILogger<HehExamStateService> _logger;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private Timer? _timer;
    private string _lastRaw = string.Empty;
    private string _lastState = "None";

    public HehExamStateService(IRulesetService rulesetService, ILogger<HehExamStateService> logger)
    {
        _rulesetService = rulesetService;
        _logger = logger;
    }

    public event EventHandler? StateChanged;

    public HehExamState? Current { get; private set; }
    public string LastEvent { get; private set; } = string.Empty;
    public DateTime LastEventAt { get; private set; } = DateTime.MinValue;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new Timer(_ => Poll(), null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer?.Dispose();
        _timer = null;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }

    private void PublishUnavailable()
    {
        if (Current is null && _lastState == "None")
        {
            return;
        }

        Current = null;
        _lastState = "None";
        _lastRaw = string.Empty;
        Dispatcher.UIThread.Post(() =>
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
            _rulesetService.NotifyStatusChanged();
        });
    }

    private void Poll()
    {
        try
        {
            if (!File.Exists(StateFilePath))
            {
                PublishUnavailable();
                return;
            }

            if (DateTime.Now - File.GetLastWriteTime(StateFilePath) > TimeSpan.FromSeconds(10))
            {
                PublishUnavailable();
                return;
            }

            var raw = File.ReadAllText(StateFilePath);
            if (string.Equals(raw, _lastRaw, StringComparison.Ordinal))
            {
                return;
            }

            var state = JsonSerializer.Deserialize<HehExamState>(raw, _jsonOptions);
            if (state is null)
            {
                return;
            }

            _lastRaw = raw;
            var previousState = _lastState;
            Current = state;
            _lastState = state.State;

            if ((previousState == "Upcoming" || previousState == "Between") &&
                state.State == "Ongoing")
            {
                LastEvent = ExamStartedEvent;
                LastEventAt = DateTime.Now;
            }
            else if (previousState == "Ongoing" &&
                     (state.State == "Between" || state.State == "Ended"))
            {
                LastEvent = ExamCollectedEvent;
                LastEventAt = DateTime.Now;
            }

            Dispatcher.UIThread.Post(() =>
            {
                StateChanged?.Invoke(this, EventArgs.Empty);
                _rulesetService.NotifyStatusChanged();
            });
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "HWWCIP 读取考试助手考试状态失败。");
        }
    }
}
