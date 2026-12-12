using System.Text.Json;

namespace HWWCIP;

public sealed class HwwcipSettingsService
{
    private sealed class SettingsData
    {
        public string ExamHelperPath { get; set; } = string.Empty;
        public bool ExamModeEnabled { get; set; }
    }

    private readonly string _settingsPath;
    private readonly SettingsData _data;

    public HwwcipSettingsService(string pluginConfigFolder)
    {
        Directory.CreateDirectory(pluginConfigFolder);
        _settingsPath = Path.Combine(pluginConfigFolder, "settings.json");
        _data = Load();
    }

    public string ExamHelperPath
    {
        get => _data.ExamHelperPath;
        set => _data.ExamHelperPath = value;
    }

    public bool ExamModeEnabled
    {
        get => _data.ExamModeEnabled;
        set => _data.ExamModeEnabled = value;
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(_data, new JsonSerializerOptions
            {
                WriteIndented = true
            }));
        }
        catch
        {
            // 插件设置保存失败不影响 ClassIsland。
        }
    }

    private SettingsData Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                return JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(_settingsPath))
                       ?? new SettingsData();
            }
        }
        catch
        {
        }

        return new SettingsData();
    }
}
