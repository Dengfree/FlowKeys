using System.Text.Json.Serialization;

namespace FlowKeys.Models;

/// <summary>持久化到 config.json 的普通应用设置。</summary>
public sealed class AppConfig
{
    // 启动行为与全局快捷键。
    public bool LaunchAtStartup { get; set; }
    public bool HideAtStartup { get; set; }
    public bool HotkeysEnabled { get; set; } = true;
    public HotkeyConfig Hotkey { get; set; } = new();
    public HotkeyConfig AutoHideHotkey { get; set; } = new() { Ctrl = true, Alt = true, Shift = false, Key = System.Windows.Input.Key.W };
    public HotkeyConfig ClickThroughHotkey { get; set; } = new() { Ctrl = true, Alt = true, Shift = false, Key = System.Windows.Input.Key.E };
    public HotkeyConfig TopRowHotkey { get; set; } = new() { Ctrl = true, Alt = true, Shift = false, Key = System.Windows.Input.Key.R };
    public HotkeyConfig SettingsHotkey { get; set; } = new() { Ctrl = true, Alt = true, Shift = false, Key = System.Windows.Input.Key.T };
    public HotkeyConfig IncreaseOpacityHotkey { get; set; } = new() { Ctrl = true, Alt = true, Shift = false, Key = System.Windows.Input.Key.Up };
    public HotkeyConfig DecreaseOpacityHotkey { get; set; } = new() { Ctrl = true, Alt = true, Shift = false, Key = System.Windows.Input.Key.Down };

    // 窗口显示模式、布局选择和多显示器位置。
    public bool AutoHideEnabled { get; set; }
    public double AutoHideDelaySeconds { get; set; } = 1.5;
    public double WindowOpacity { get; set; } = 0.85;
    public bool ClickThrough { get; set; }
    public string KeyboardLayoutName { get; set; } = "QWERTY";
    public bool ShowAltLayout { get; set; }
    public string AltLayoutName { get; set; } = "QWERTY";
    public bool LearningModeEnabled { get; set; }
    public bool ReactiveShiftEnabled { get; set; } = true;
    public bool UseUserLayouts { get; set; }
    public bool KanataEnabled { get; set; }
    public bool HideOnDefaultLayer { get; set; }
    public bool KeyboardFollowsMouse { get; set; }
    public bool RememberWindowPosition { get; set; } = true;
    public string? WindowMonitor { get; set; }
    public double WindowOffsetX { get; set; }
    public double WindowOffsetY { get; set; }
    public bool HasSavedWindowPosition { get; set; }
    public string KeymapStyle { get; set; } = "Staggered";
    public bool ShowTopRow { get; set; }
    public bool ShowGraveKey { get; set; }
    public bool Use6ColumnLayout { get; set; }
    public double SplitWidth { get; set; } = 200;
    public double LastRowSplitWidth { get; set; } = 90;
    public double KeyboardScale { get; set; } = 1.0;

    // 按键尺寸、边框与阴影。
    public double KeySize { get; set; } = 42;
    public double KeyPadding { get; set; } = 2;
    public double SpaceWidth { get; set; } = 262;
    public double KeyBorderRadius { get; set; } = 11;
    public double KeyBorderThickness { get; set; }
    public double KeyShadowBlurRadius { get; set; }
    public double KeyShadowOffsetX { get; set; } = 2;
    public double KeyShadowOffsetY { get; set; } = 2;

    // 字体和字号。
    public string FontFamily { get; set; } = "DM Mono";
    public string FontWeight { get; set; } = "Medium";
    public double KeyFontSize { get; set; } = 16;
    public double SpaceFontSize { get; set; } = 15;

    // 定位标记的尺寸和位置。
    public bool MarkersEnabled { get; set; } = true;
    public double MarkerOffset { get; set; } = 8;
    public double MarkerWidth { get; set; } = 8;
    public double MarkerHeight { get; set; } = 2;
    public double MarkerBorderRadius { get; set; } = 3;

    // 未按下键帽和统一文字颜色使用 CSS #RRGGBBAA；其他颜色继续使用 WPF #AARRGGBB。
    public int ColorFormatVersion { get; set; } = 1;
    public string KeyPressedColor { get; set; } = "#FFA87FFB";
    public string KeyNotPressedColor { get; set; } = "#10151DE6";
    public string KeyTextColor { get; set; } = "#FAFBFEFF";
    public string MarkerPressedColor { get; set; } = "#FF10151D";
    public string MarkerNotPressedColor { get; set; } = "#FFFAFBFE";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TextPressedColor { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TextNotPressedColor { get; set; }
    public string BorderPressedColor { get; set; } = "#FF000000";
    public string BorderNotPressedColor { get; set; } = "#FFFFFFFF";

    // 按键动画参数。
    public bool AnimationEnabled { get; set; } = true;
    public string AnimationStyle { get; set; } = "Raise";
    public double AnimationDuration { get; set; } = 80;
    public double AnimationScale { get; set; } = 2;

    // 学习模式下各手指负责区域的颜色。
    public string PinkyLeftColor { get; set; } = "#FFED3345";
    public string RingLeftColor { get; set; } = "#FFFAA71D";
    public string MiddleLeftColor { get; set; } = "#FF70C27B";
    public string IndexLeftColor { get; set; } = "#FF00AFEB";
    public string IndexRightColor { get; set; } = "#FF5985BF";
    public string MiddleRightColor { get; set; } = "#FF97D6F5";
    public string RingRightColor { get; set; } = "#FFFFE8A0";
    public string PinkyRightColor { get; set; } = "#FFBDE0BF";
}
