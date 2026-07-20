using System.IO;
using System.Text.Json;
using FlowKeys.Infrastructure;
using FlowKeys.Models;

namespace FlowKeys.Services;

/// <summary>负责普通应用配置的 JSON 读取、保存和容错恢复。</summary>
public sealed class ConfigService : IConfigService
{
    private readonly string configPath;

    public ConfigService(string? configPath = null)
    {
        this.configPath = configPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FlowKeys",
            "config.json");
    }

    // 文件不存在或内容无效时返回安全默认配置，避免阻止应用启动。
    public AppConfig Load()
    {
        try
        {
            if (!File.Exists(configPath))
                return new AppConfig();

            string json = File.ReadAllText(configPath);
            bool usesCssColors = HasColorFormatVersion(json);
            AppConfig config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            Normalize(config, migrateLegacyColors: !usesCssColors);
            return config;
        }
        catch (Exception exception)
        {
            AppLogger.Error(nameof(ConfigService), "读取设置失败，已使用默认设置", exception);
            return new AppConfig();
        }
    }

    // 保存前创建配置目录；写入失败只记录日志，不中断主程序。
    public void Save(AppConfig config)
    {
        try
        {
            Normalize(config, migrateLegacyColors: false);
            Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
            string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(configPath, json);
        }
        catch (Exception exception)
        {
            AppLogger.Error(nameof(ConfigService), "保存设置失败", exception);
        }
    }

    // 修复旧配置或显式 null 中缺失的快捷键对象。
    private static void Normalize(AppConfig config, bool migrateLegacyColors)
    {
        var defaults = new AppConfig();
        config.Hotkey ??= defaults.Hotkey;
        config.AutoHideHotkey ??= defaults.AutoHideHotkey;
        config.ClickThroughHotkey ??= defaults.ClickThroughHotkey;
        config.TopRowHotkey ??= defaults.TopRowHotkey;
        config.SettingsHotkey ??= defaults.SettingsHotkey;
        config.IncreaseOpacityHotkey ??= defaults.IncreaseOpacityHotkey;
        config.DecreaseOpacityHotkey ??= defaults.DecreaseOpacityHotkey;

        if (migrateLegacyColors)
        {
            config.KeyNotPressedColor = CssColor.FromWpf(
                config.KeyNotPressedColor,
                CssColor.DefaultKeyBackground);
            config.KeyTextColor = CssColor.FromWpf(
                config.TextNotPressedColor ?? config.TextPressedColor,
                CssColor.DefaultKeyText);
        }
        else
        {
            config.KeyNotPressedColor = CssColor.Normalize(
                config.KeyNotPressedColor,
                CssColor.DefaultKeyBackground);
            config.KeyTextColor = CssColor.Normalize(config.KeyTextColor, CssColor.DefaultKeyText);
        }

        config.TextPressedColor = null;
        config.TextNotPressedColor = null;
        config.ColorFormatVersion = 1;
    }

    private static bool HasColorFormatVersion(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateObject().Any(property =>
            property.Name.Equals(nameof(AppConfig.ColorFormatVersion), StringComparison.OrdinalIgnoreCase));
    }
}
