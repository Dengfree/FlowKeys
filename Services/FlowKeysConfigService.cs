using System.Diagnostics;
using System.IO;
using System.Text.Json;
using FlowKeys.Models;

namespace FlowKeys.Services;

/// <summary>管理用户布局、别名、Shift 映射和 Kanata 参数等高级配置。</summary>
public sealed class FlowKeysConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    public FlowKeysConfigService(string? configPath = null)
    {
        ConfigPath = configPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FlowKeys",
            "flowkeys_config.json");
    }

    public string ConfigPath { get; }

    // 高级配置允许注释和尾随逗号，方便用户手工维护 JSON。
    public FlowKeysConfig Load()
    {
        EnsureExists();
        try
        {
            string json = File.ReadAllText(ConfigPath);
            FlowKeysConfig config = JsonSerializer.Deserialize<FlowKeysConfig>(json, JsonOptions) ?? new FlowKeysConfig();
            Normalize(config);
            return config;
        }
        catch (Exception exception)
        {
            AppLogger.Error(nameof(FlowKeysConfigService), "读取高级配置失败", exception);
            return new FlowKeysConfig();
        }
    }

    // 补齐可空集合，并过滤无法用于构建键盘的无效布局。
    private static void Normalize(FlowKeysConfig config)
    {
        config.UserLayouts ??= [];
        config.CustomShiftMappings ??= [];
        config.CustomAliases ??= [];
        config.IgnoredKeys ??= [];
        config.CustomKeys ??= new CustomKeysConfig();
        config.CustomKeys.KeyCodeMap ??= [];
        config.CustomKeys.KeyCodeShiftMap ??= [];
        config.UserLayouts.RemoveAll(layout => layout is null || string.IsNullOrWhiteSpace(layout.Name) || layout.Keys is null);
        foreach (KeyboardLayout layout in config.UserLayouts)
        {
            for (int index = 0; index < layout.Keys.Count; index++)
                layout.Keys[index] ??= [];
        }
    }

    // 使用系统关联的编辑器打开高级配置文件。
    public void Open()
    {
        EnsureExists();
        Process.Start(new ProcessStartInfo(ConfigPath) { UseShellExecute = true });
    }

    // 首次运行时创建最小可用模板。
    private void EnsureExists()
    {
        if (File.Exists(ConfigPath))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
        var initial = new FlowKeysConfig
        {
            DefaultUserLayout = "QWERTY"
        };
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(initial, JsonOptions));
    }
}