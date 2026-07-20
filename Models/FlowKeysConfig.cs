namespace FlowKeys.Models;

/// <summary>持久化到 flowkeys_config.json 的布局、映射和 Kanata 高级设置。</summary>
public sealed class FlowKeysConfig
{
    public string? DefaultUserLayout { get; set; }
    public string? AltLayout { get; set; }
    public List<KeyboardLayout> UserLayouts { get; set; } = [];
    public Dictionary<string, string> CustomShiftMappings { get; set; } = [];
    public Dictionary<string, List<string>> CustomAliases { get; set; } = [];
    public CustomKeysConfig CustomKeys { get; set; } = new();
    public List<string> IgnoredKeys { get; set; } = [];
    public string KanataHost { get; set; } = "127.0.0.1";
    public int KanataPort { get; set; } = 4039;
}

/// <summary>将自定义布局符号绑定到普通或 Shift 组合虚拟键码。</summary>
public sealed class CustomKeysConfig
{
    public Dictionary<string, int> KeyCodeMap { get; set; } = [];
    public Dictionary<string, int> KeyCodeShiftMap { get; set; } = [];
}