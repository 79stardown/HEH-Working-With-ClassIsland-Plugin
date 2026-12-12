using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace HWWCIP;

[ComponentInfo(
    "B0F4D7C2-6B6B-4EB2-9F5B-7A3A0E6D4C21",
    "考试日程",
    "\uE787",
    "显示桓月的考试助手当前考程与考试状态。")]
public sealed class ExamScheduleComponent : ComponentBase
{
    private readonly HehExamStateService _stateService;
    private readonly TextBlock _title;
    private readonly TextBlock _main;
    private readonly TextBlock _detail;

    public ExamScheduleComponent(HehExamStateService stateService)
    {
        _stateService = stateService;

        _title = new TextBlock
        {
            Text = "考试日程",
            FontSize = 12,
            Opacity = 0.72
        };
        _main = new TextBlock
        {
            Text = "暂无考试",
            FontSize = 18,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap
        };
        _detail = new TextBlock
        {
            Text = "等待桓月的考试助手",
            FontSize = 12,
            Opacity = 0.72,
            TextWrapping = TextWrapping.Wrap
        };

        Content = new StackPanel
        {
            Spacing = 2,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children = { _title, _main, _detail }
        };

        AttachedToVisualTree += OnAttached;
        DetachedFromVisualTree += OnDetached;
    }

    private void OnAttached(object? sender, Avalonia.VisualTreeAttachmentEventArgs e)
    {
        _stateService.StateChanged += OnStateChanged;
        UpdateDisplay();
    }

    private void OnDetached(object? sender, Avalonia.VisualTreeAttachmentEventArgs e)
    {
        _stateService.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(UpdateDisplay);
    }

    private void UpdateDisplay()
    {
        var state = _stateService.Current;
        if (state is null || state.State == "None")
        {
            _main.Text = "暂无考试";
            _detail.Text = "等待桓月的考试助手";
            return;
        }

        switch (state.State)
        {
            case "Ongoing":
                _main.Text = $"考试中 · {state.Subject}";
                _detail.Text = $"{state.Start}–{state.End}";
                break;
            case "Upcoming":
            case "Between":
                _main.Text = $"下一场 · {state.Subject}";
                _detail.Text = $"{state.Start}–{state.End}";
                break;
            case "Ended":
                _main.Text = $"考试已结束 · {state.Subject}";
                _detail.Text = $"{state.Start}–{state.End}";
                break;
            default:
                _main.Text = "暂无考试";
                _detail.Text = "等待桓月的考试助手";
                break;
        }
    }
}
