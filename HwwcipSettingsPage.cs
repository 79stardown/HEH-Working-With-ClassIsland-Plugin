using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;

namespace HWWCIP;

[SettingsPageInfo("hwwcip.settings", "HWWCIP 联动", "\uE71D", "\uE71D")]
public sealed class HwwcipSettingsPage : SettingsPageBase
{
    private readonly HwwcipSettingsService _settings;
    private readonly TextBox _pathBox = new()
    {
        Watermark = @"例如 C:\Program Files\ExamHelper\ExamHelper.exe",
        HorizontalAlignment = HorizontalAlignment.Stretch
    };
    private readonly ToggleSwitch _examModeSwitch = new()
    {
        OnContent = "已开启",
        OffContent = "已关闭"
    };

    public HwwcipSettingsPage(HwwcipSettingsService settings)
    {
        _settings = settings;
        _pathBox.Text = settings.ExamHelperPath;
        _examModeSwitch.IsChecked = settings.ExamModeEnabled;

        var browseButton = new Button
        {
            Content = "选择考试助手",
            Margin = new Thickness(8, 0, 0, 0)
        };
        browseButton.Click += OnBrowseClick;

        var pathPanel = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children = { _pathBox, browseButton }
        };
        Grid.SetColumn(browseButton, 1);

        _pathBox.LostFocus += (_, _) =>
        {
            _settings.ExamHelperPath = _pathBox.Text?.Trim() ?? string.Empty;
            _settings.Save();
        };
        _examModeSwitch.IsCheckedChanged += (_, _) =>
        {
            _settings.ExamModeEnabled = _examModeSwitch.IsChecked == true;
            _settings.Save();
        };

        var examModePanel = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                _examModeSwitch,
                new TextBlock
                {
                    Text = "考试模式：开启后，从第一场考试开始到当天最后一场考试结束，临时关闭 ClassIsland 的所有提醒；两场考试之间也保持关闭，开考前和最后一场结束后恢复。",
                    FontSize = 12,
                    Opacity = 0.7,
                    TextWrapping = TextWrapping.Wrap
                }
            }
        };

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Spacing = 16,
                Margin = new Thickness(4),
                Children =
                {
                    new TextBlock
                    {
                        Text = "HWWCIP · 桓月考试助手联动",
                        FontSize = 24,
                        FontWeight = Avalonia.Media.FontWeight.SemiBold
                    },
                    new TextBlock
                    {
                        Text = "考试助手已经在运行时，「启动考试助手全屏」会直接唤醒现有实例，不需要填写路径；仅在需要从关闭状态启动时填写 ExamHelper.exe 路径。",
                        TextWrapping = TextWrapping.Wrap,
                        Opacity = 0.75
                    },
                    new TextBlock { Text = "考试助手路径" },
                    pathPanel,
                    new Border
                    {
                        Height = 1,
                        Background = Avalonia.Media.Brushes.Gray,
                        Opacity = 0.25
                    },
                    new TextBlock { Text = "考试模式" },
                    examModePanel
                }
            }
        };
    }

    private async void OnBrowseClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
        {
            return;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "选择 ExamHelper.exe",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("考试助手")
                {
                    Patterns = ["ExamHelper.exe", "*.exe"]
                }
            ]
        });

        if (files.Count == 0)
        {
            return;
        }

        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        _pathBox.Text = path;
        _settings.ExamHelperPath = path;
        _settings.Save();
    }
}
