using Avalonia.Controls;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Shared;

namespace HWWCIP;

public sealed class ExamEventRuleSettings
{
    public string Event { get; set; } = HehExamStateService.ExamStartedEvent;
}

public sealed class ExamEventRuleSettingsControl : RuleSettingsControlBase<ExamEventRuleSettings>
{
    private readonly ComboBox _eventBox;

    public ExamEventRuleSettingsControl()
    {
        _eventBox = new ComboBox
        {
            ItemsSource = new[] { "开考", "收卷" },
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
        };
        _eventBox.SelectionChanged += (_, _) =>
        {
            var settings = Settings;
            if (settings is null)
            {
                return;
            }

            settings.Event = _eventBox.SelectedIndex == 1
                ? HehExamStateService.ExamCollectedEvent
                : HehExamStateService.ExamStartedEvent;
        };

        Content = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "考试事态变化为" },
                _eventBox
            }
        };

        AttachedToVisualTree += (_, _) => SyncSelection();
    }

    private void SyncSelection()
    {
        var settings = Settings;
        _eventBox.SelectedIndex = settings?.Event == HehExamStateService.ExamCollectedEvent ? 1 : 0;
    }

    public static bool Handle(object? settings)
    {
        var service = IAppHost.TryGetService<HehExamStateService>();
        if (service is null)
        {
            return false;
        }

        var selectedEvent = (settings as ExamEventRuleSettings)?.Event ?? HehExamStateService.ExamStartedEvent;
        return string.Equals(service.LastEvent, selectedEvent, StringComparison.Ordinal) &&
               (DateTime.Now - service.LastEventAt).TotalSeconds <= 10;
    }
}
