using System.Diagnostics;
using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;

namespace HWWCIP;

[ActionInfo("hwwcip.exam.launch-fullscreen", "启动考试助手全屏", "\uE7C3")]
public sealed class LaunchExamHelperAction : ActionBase
{
    private const string FullscreenEventName = @"Local\HuanYueExamHelper.ShowFullscreen";
    private readonly HwwcipSettingsService _settings;

    public LaunchExamHelperAction(HwwcipSettingsService settings)
    {
        _settings = settings;
    }

    protected override async Task OnInvoke()
    {
        await base.OnInvoke();

        // 考试助手已经在运行时，直接唤醒现有实例，避免再启动一个进程。
        if (TrySignalRunningInstance())
        {
            return;
        }

        var path = _settings.ExamHelperPath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            path = FindRunningExamHelperPath();
        }

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            Arguments = "--fullscreen",
            UseShellExecute = true
        });
    }

    private static bool TrySignalRunningInstance()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using var signal = EventWaitHandle.OpenExisting(FullscreenEventName);
            signal.Set();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? FindRunningExamHelperPath()
    {
        foreach (var process in Process.GetProcessesByName("ExamHelper"))
        {
            try
            {
                var path = process.MainModule?.FileName;
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    return path;
                }
            }
            catch
            {
                // 访问其他完整性级别进程的路径可能失败。
            }
            finally
            {
                process.Dispose();
            }
        }

        return null;
    }
}
