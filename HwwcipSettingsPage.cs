using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using FluentAvalonia.UI.Controls;

namespace HWWCIP;

[SettingsPageInfo("hwwcip.settings", "HWWCIP 联动", "\uE71D", "\uE71D")]
public sealed class HwwcipSettingsPage : SettingsPageBase
{
    private const string RepositoryUrl = "https://github.com/79stardown/HEH-Working-With-ClassIsland-Plugin";
    private const string LicenseUrl = RepositoryUrl + "/blob/main/LICENSE";
    private const string Codename = "Aha（阿哈）";

    private readonly HwwcipSettingsService _settings;
    private readonly TextBox _pathBox = new()
    {
        Watermark = @"例如 C:\Program Files\ExamHelper\ExamHelper.exe",
        Width = 320
    };
    private readonly ToggleSwitch _examModeSwitch = new()
    {
        OnContent = "开",
        OffContent = "关",
        VerticalAlignment = VerticalAlignment.Center
    };

    public HwwcipSettingsPage(HwwcipSettingsService settings)
    {
        _settings = settings;
        _pathBox.Text = settings.ExamHelperPath;
        _examModeSwitch.IsChecked = settings.ExamModeEnabled;

        var browseButton = new Button
        {
            Content = "选择",
            Margin = new Thickness(6, 0, 0, 0)
        };
        browseButton.Click += OnBrowseClick;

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

        var pathFooter = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 0,
            Children = { _pathBox, browseButton }
        };

        var pathExpander = new SettingsExpander
        {
            Header = "考试助手路径",
            Description = "考试助手已经在运行时，自动化行动会直接唤醒现有实例；仅在从关闭状态启动时需要填写 ExamHelper.exe 路径。",
            IconSource = new SymbolIconSource { Symbol = Symbol.OpenFile },
            Footer = pathFooter
        };

        var examModeExpander = new SettingsExpander
        {
            Header = "考试模式",
            Description = "开启后，从第一场考试开始到当天最后一场考试结束，临时关闭 ClassIsland 的所有提醒；两场考试之间也保持关闭，开考前和最后一场结束后恢复。",
            IconSource = new SymbolIconSource { Symbol = Symbol.Clock },
            Footer = _examModeSwitch
        };

        var aboutVersion = typeof(HwwcipSettingsPage).Assembly.GetName().Version?.ToString(4) ?? "0.0.1.0";
        var aboutExpander = new SettingsExpander
        {
            Header = "关于 HWWCIP",
            Description = $"版本 {aboutVersion} · {Codename}",
            IconSource = new SymbolIconSource { Symbol = Symbol.Help },
            IsExpanded = true
        };
        aboutExpander.Items.Add(new SettingsExpanderItem
        {
            Content = "仓库",
            Description = "github.com/79stardown/HEH-Working-With-ClassIsland-Plugin",
            Footer = CreateHyperlinkButton("打开仓库", RepositoryUrl)
        });
        aboutExpander.Items.Add(new SettingsExpanderItem
        {
            Content = "开源协议",
            Description = "MIT License",
            Footer = CreateHyperlinkButton("查看许可", LicenseUrl)
        });

        var container = new StackPanel
        {
            Spacing = 8,
            Children = { pathExpander, examModeExpander, aboutExpander }
        };
        container.Classes.Add("settings-container");
        container.Classes.Add("animated-intro");

        Content = new ScrollViewer
        {
            Content = container,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }

    private static HyperlinkButton CreateHyperlinkButton(string text, string url)
    {
        var button = new HyperlinkButton
        {
            Content = text,
            Padding = new Thickness(4, 0, 4, 0)
        };
        button.Click += (_, _) => OpenUrl(url);
        return button;
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch
        {
            // 浏览器启动失败不影响插件设置。
        }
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
