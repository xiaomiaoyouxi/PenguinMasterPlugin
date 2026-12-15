using System.Text.Json;
using PenguinMaster.Settings;

namespace PenguinMaster.Services;

/// <summary>
/// 企鹅大师全局设置持久化服务。设置文件存放于插件目录 settings.json。
/// </summary>
public static class PluginSettingsService
{
    private static readonly object Sync = new();
    private static PluginSettings? _current;
    private static string SettingsPath => Path.Combine(
        Path.GetDirectoryName(typeof(PluginSettingsService).Assembly.Location) ?? AppContext.BaseDirectory,
        "settings.json");

    public static PluginSettings Current
    {
        get
        {
            lock (Sync)
            {
                if (_current is not null) return _current;
                _current = Load();
                return _current;
            }
        }
    }

    private static PluginSettings Load()
    {
        try
        {
            var path = SettingsPath;
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<PluginSettings>(json);
                if (loaded is not null) return loaded;
            }
        }
        catch { /* 使用默认值 */ }
        return new PluginSettings();
    }

    public static void Save(PluginSettings settings)
    {
        lock (Sync)
        {
            try
            {
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
                _current = settings;
            }
            catch { /* 保存失败时保留内存值 */ }
        }
    }
}
