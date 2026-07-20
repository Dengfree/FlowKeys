using System.Windows.Input;
using System.Windows;
using System.Windows.Media;
using System.Collections.ObjectModel;
using FlowKeys.Infrastructure;
using FlowKeys.Models;
using FlowKeys.Services;
using NativeMethods = FlowKeys.Infrastructure.WinApi;

namespace FlowKeys.ViewModels;

/// <summary>构建键盘界面，并同步物理按键、虚拟修饰键和布局显示状态。</summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private enum ShiftState
    {
        Off,
        Once,
        Locked
    }

    private static readonly IReadOnlyDictionary<char, char> DefaultShiftSymbolMap = new Dictionary<char, char>
    {
        ['`'] = '~', ['1'] = '!', ['2'] = '@', ['3'] = '#', ['4'] = '$',
        ['5'] = '%', ['6'] = '^', ['7'] = '&', ['8'] = '*', ['9'] = '(',
        ['0'] = ')', ['-'] = '_', ['='] = '+', ['['] = '{', [']'] = '}',
        ['\\'] = '|', [';'] = ':', ['\''] = '"', [','] = '<', ['.'] = '>',
        ['/'] = '?'
    };

    private readonly AppConfig config;
    private readonly IKeyboardInputService keyboardInputService;
    private readonly List<KeyboardKeyViewModel> allKeys;
    private readonly HashSet<int> pressedVirtualKeys = [];
    private ShiftState onScreenShiftState;
    private DateTime lastShiftClickTime = DateTime.MinValue;
    private bool isPhysicalShiftPressed;
    private bool isCapsLock;
    private bool isCtrlPressed;
    private bool isAltPressed;
    private bool isWinPressed;
    private bool isFnPressed;
    private bool reactiveShiftEnabled = true;
    private IReadOnlyDictionary<string, string> customShiftMappings = new Dictionary<string, string>();
    private KeyboardLayout currentLayout = KeyboardLayoutCatalog.BuiltIn[0];
    private KeyboardLayout? altLayout;

    public MainWindowViewModel(AppConfig config, IKeyboardInputService keyboardInputService)
    {
        this.config = config;
        this.keyboardInputService = keyboardInputService;

        // 固定按键集合保留用于兼容叠加布局；实际主键盘由 BuildKeyboardRows 动态生成。
        NumberRow =
        [
            Symbol("Backquote", "`"), Symbol("Digit1", "1"), Symbol("Digit2", "2"),
            Symbol("Digit3", "3"), Symbol("Digit4", "4"), Symbol("Digit5", "5"),
            Symbol("Digit6", "6"), Symbol("Digit7", "7"), Symbol("Digit8", "8"),
            Symbol("Digit9", "9"), Symbol("Digit0", "0"), Symbol("Minus", "-"),
            Symbol("Equals", "="), Special("Backspace", "Back", "Back")
        ];
        QwertyRow =
        [
            Special("Tab", "Tab", "Tab"), Letter("KeyQ", "Q"), Letter("KeyW", "W"),
            Letter("KeyE", "E"), Letter("KeyR", "R"), Letter("KeyT", "T"),
            Letter("KeyY", "Y"), Letter("KeyU", "U"), Letter("KeyI", "I"),
            Letter("KeyO", "O"), Letter("KeyP", "P"), Symbol("LeftBracket", "["),
            Symbol("RightBracket", "]"), Symbol("Backslash", "\\")
        ];
        HomeRow =
        [
            Special("CapsLock", "Caps", "Caps"), Letter("KeyA", "A"), Letter("KeyS", "S"),
            Letter("KeyD", "D"), Letter("KeyF", "F"), Letter("KeyG", "G"),
            Letter("KeyH", "H"), Letter("KeyJ", "J"), Letter("KeyK", "K"),
            Letter("KeyL", "L"), Symbol("Semicolon", ";"), Symbol("Quote", "'"),
            Special("Enter", "Enter", "Enter")
        ];
        ShiftRow =
        [
            Special("LeftShift", "Shift", "Shift"), Letter("KeyZ", "Z"), Letter("KeyX", "X"),
            Letter("KeyC", "C"), Letter("KeyV", "V"), Letter("KeyB", "B"),
            Letter("KeyN", "N"), Letter("KeyM", "M"), Symbol("Comma", ","),
            Symbol("Period", "."), Symbol("Slash", "/"), Special("RightShift", "Shift", "Shift")
        ];
        ModifierRow =
        [
            Special("LeftCtrl", "Ctrl", "Ctrl"), Special("LeftWin", "Win", "Win"),
            Special("LeftAlt", "Alt", "Alt"), Special("Space", "Space", " "),
            Special("RightAlt", "Alt", "Alt"), Special("Fn", "Fn", "Fn"),
            Special("RightCtrl", "Ctrl", "Ctrl")
        ];
        allKeys = NumberRow.Concat(QwertyRow).Concat(HomeRow).Concat(ShiftRow).Concat(ModifierRow).ToList();
        OverlayTopRow = QwertyRow.Where(key => key.Id is not "Tab" and not "Backslash").ToArray();
        OverlayHomeRow = HomeRow.Where(key => !key.IsSpecial).ToArray();
        OverlayBottomRow = ShiftRow.Where(key => !key.IsSpecial).ToArray();
        OverlaySpaceRow = ModifierRow.Where(key => key.Id == "Space").ToArray();

        KeyCommand = new RelayCommand<KeyboardKeyViewModel>(ExecuteKey);
        MinimizeCommand = new RelayCommand(() => RequestMinimize?.Invoke(this, EventArgs.Empty));
        ExitCommand = new RelayCommand(() => RequestExit?.Invoke(this, EventArgs.Empty));
        ApplyPreferences(config);
        RefreshKeyLabels();
    }

    public event EventHandler? RequestMinimize;
    public event EventHandler? RequestExit;

    public ICommand KeyCommand { get; }
    public ICommand MinimizeCommand { get; }
    public ICommand ExitCommand { get; }
    public IReadOnlyList<KeyboardKeyViewModel> NumberRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> QwertyRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> HomeRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> ShiftRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> ModifierRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> OverlayTopRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> OverlayHomeRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> OverlayBottomRow { get; }
    public IReadOnlyList<KeyboardKeyViewModel> OverlaySpaceRow { get; }
    public ObservableCollection<KeyboardRowViewModel> KeyboardRows { get; } = [];

    public string InfoText => $"快捷键: {config.Hotkey.GetDisplayString()}， ESC隐藏键盘";
    public string CurrentLayoutName => currentLayout.Name;
    public double KeyboardScale => Math.Clamp(config.KeyboardScale, 0.5, 2.0);
    public double KeySize => config.KeySize;
    public Thickness KeyMargin => new(config.KeyPadding);
    public double SpaceWidth => config.SpaceWidth;
    public CornerRadius KeyCornerRadius => new(config.KeyBorderRadius);
    public Thickness KeyBorderThickness => new(config.KeyBorderThickness);
    public double KeyShadowBlurRadius => config.KeyShadowBlurRadius;
    public double KeyShadowDepth => Math.Sqrt(
        config.KeyShadowOffsetX * config.KeyShadowOffsetX +
        config.KeyShadowOffsetY * config.KeyShadowOffsetY);
    public double KeyShadowDirection => Math.Atan2(-config.KeyShadowOffsetY, config.KeyShadowOffsetX) * 180 / Math.PI;
    public System.Windows.Media.FontFamily KeyFontFamily => IsSystemFontAvailable(config.FontFamily)
        ? new System.Windows.Media.FontFamily(config.FontFamily)
        : new System.Windows.Media.FontFamily(
            new Uri("pack://application:,,,/"),
            "./Assets/Fonts/#DM Mono");
    public FontWeight KeyFontWeight => config.FontWeight switch
    {
        "Thin" => FontWeights.Thin,
        "ExtraLight" => FontWeights.ExtraLight,
        "Light" => FontWeights.Light,
        "Normal" => FontWeights.Normal,
        "SemiBold" => FontWeights.SemiBold,
        "Bold" => FontWeights.Bold,
        "ExtraBold" => FontWeights.ExtraBold,
        "Black" => FontWeights.Black,
        _ => FontWeights.Medium
    };
    public double KeyFontSize => config.KeyFontSize;
    public double SpaceFontSize => config.SpaceFontSize;
    public bool MarkersEnabled => config.MarkersEnabled;
    public Thickness MarkerMargin => new(0, 0, 0, config.MarkerOffset);
    public double MarkerWidth => config.MarkerWidth;
    public double MarkerHeight => config.MarkerHeight;
    public CornerRadius MarkerCornerRadius => new(config.MarkerBorderRadius);
    public string KeyPressedColor => config.KeyPressedColor;
    public string KeyNotPressedColor => CssColor.ToWpf(config.KeyNotPressedColor, CssColor.DefaultKeyBackground);
    public string KeyTextColor => CssColor.ToWpf(config.KeyTextColor, CssColor.DefaultKeyText);
    public string BorderPressedColor => config.BorderPressedColor;
    public string BorderNotPressedColor => config.BorderNotPressedColor;
    public string MarkerPressedColor => config.MarkerPressedColor;
    public string MarkerNotPressedColor => config.MarkerNotPressedColor;
    public bool AnimationEnabled => config.AnimationEnabled;
    public string AnimationStyle => config.AnimationStyle;
    public double AnimationDuration => config.AnimationDuration;
    public double AnimationScale => config.AnimationScale;

    private bool IsShiftActive => isPhysicalShiftPressed || onScreenShiftState != ShiftState.Off;

    public void RefreshInfoText()
    {
        OnPropertyChanged(nameof(InfoText));
    }

    // 根据普通配置和高级布局配置重新选择布局并完整刷新键盘外观。
    public void ApplyPreferences(AppConfig settings, FlowKeysConfig? userConfig = null)
    {
        IEnumerable<KeyboardLayout> userLayouts = userConfig?.UserLayouts ?? [];
        KeyboardLayout? selected = KeyboardLayoutCatalog.Find(settings.KeyboardLayoutName, userLayouts);
        if (selected is null && settings.UseUserLayouts)
            selected = KeyboardLayoutCatalog.Find(userConfig?.DefaultUserLayout, userLayouts);
        currentLayout = selected ?? KeyboardLayoutCatalog.BuiltIn[0];

        altLayout = settings.ShowAltLayout
            ? KeyboardLayoutCatalog.Find(settings.AltLayoutName, userLayouts)
            : null;
        reactiveShiftEnabled = settings.ReactiveShiftEnabled;
        customShiftMappings = userConfig?.CustomShiftMappings ?? new Dictionary<string, string>();

        BuildKeyboardRows(settings, userConfig);

        ApplyLayoutRow(OverlayTopRow, currentLayout, altLayout, 1);
        ApplyLayoutRow(OverlayHomeRow, currentLayout, altLayout, 2);
        ApplyLayoutRow(OverlayBottomRow, currentLayout, altLayout, 3);
        ApplyLearningColors(settings.LearningModeEnabled);
        NotifyAppearanceChanged();
        OnPropertyChanged(nameof(CurrentLayoutName));
        RefreshKeyLabels();
    }

    // 颜色拖动时只刷新已有按键和相关绑定，避免完整重建键盘布局。
    public void ApplyColorPreview(string propertyName, string color)
    {
        switch (propertyName)
        {
            case nameof(AppConfig.KeyPressedColor):
                config.KeyPressedColor = color;
                OnPropertyChanged(nameof(KeyPressedColor));
                break;
            case nameof(AppConfig.KeyNotPressedColor):
                config.KeyNotPressedColor = CssColor.Normalize(color, CssColor.DefaultKeyBackground);
                ApplyLearningColors(config.LearningModeEnabled);
                OnPropertyChanged(nameof(KeyNotPressedColor));
                break;
            case nameof(AppConfig.KeyTextColor):
                config.KeyTextColor = CssColor.Normalize(color, CssColor.DefaultKeyText);
                OnPropertyChanged(nameof(KeyTextColor));
                break;
            case nameof(AppConfig.MarkerPressedColor):
                config.MarkerPressedColor = color;
                OnPropertyChanged(nameof(MarkerPressedColor));
                break;
            case nameof(AppConfig.MarkerNotPressedColor):
                config.MarkerNotPressedColor = color;
                OnPropertyChanged(nameof(MarkerNotPressedColor));
                break;
            case nameof(AppConfig.BorderPressedColor):
                config.BorderPressedColor = color;
                OnPropertyChanged(nameof(BorderPressedColor));
                break;
            case nameof(AppConfig.BorderNotPressedColor):
                config.BorderNotPressedColor = color;
                OnPropertyChanged(nameof(BorderNotPressedColor));
                break;
            case nameof(AppConfig.PinkyLeftColor): config.PinkyLeftColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.RingLeftColor): config.RingLeftColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.MiddleLeftColor): config.MiddleLeftColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.IndexLeftColor): config.IndexLeftColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.IndexRightColor): config.IndexRightColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.MiddleRightColor): config.MiddleRightColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.RingRightColor): config.RingRightColor = color; RefreshLearningColors(); break;
            case nameof(AppConfig.PinkyRightColor): config.PinkyRightColor = color; RefreshLearningColors(); break;
        }
    }

    private void RefreshLearningColors()
    {
        if (config.LearningModeEnabled)
            ApplyLearningColors(true);
    }

    // 临时应用指定层布局，不覆盖用户持久化的默认布局名称。
    public void ApplyLayout(KeyboardLayout layout, AppConfig settings, FlowKeysConfig? userConfig = null)
    {
        string originalLayoutName = settings.KeyboardLayoutName;
        settings.KeyboardLayoutName = layout.Name;
        ApplyPreferences(settings, userConfig);
        settings.KeyboardLayoutName = originalLayoutName;
    }

    // 把布局中的同一行文本映射到现有按键，并附加备用布局字符。
    private static void ApplyLayoutRow(
        IReadOnlyList<KeyboardKeyViewModel> keys,
        KeyboardLayout primary,
        KeyboardLayout? secondary,
        int rowIndex)
    {
        IReadOnlyList<string> primaryRow = primary.Keys.Count > rowIndex ? primary.Keys[rowIndex] : [];
        IReadOnlyList<string> secondaryRow = secondary?.Keys.Count > rowIndex ? secondary.Keys[rowIndex] : [];

        for (int index = 0; index < keys.Count; index++)
        {
            keys[index].SetLayoutText(index < primaryRow.Count ? primaryRow[index] : string.Empty);
            keys[index].SecondaryText = index < secondaryRow.Count ? secondaryRow[index] : string.Empty;
        }
    }

    // 学习模式按手指分区着色；功能键仍使用普通按键颜色。
    private void ApplyLearningColors(bool enabled)
    {
        foreach (KeyboardKeyViewModel key in allKeys)
        {
            if (key.IsSpacer)
                continue;
            key.NormalBackground = enabled && key.Kind is not KeyboardKeyKind.Special
                ? GetFingerColor(key)
                : KeyNotPressedColor;
        }

        ApplyRowColors(OverlayTopRow, enabled);
        ApplyRowColors(OverlayHomeRow, enabled);
        ApplyRowColors(OverlayBottomRow, enabled);
        foreach (KeyboardKeyViewModel key in OverlaySpaceRow)
            key.NormalBackground = KeyNotPressedColor;
    }

    private void ApplyRowColors(IReadOnlyList<KeyboardKeyViewModel> row, bool enabled)
    {
        string[] colors =
        [
            config.PinkyLeftColor, config.RingLeftColor, config.MiddleLeftColor,
            config.IndexLeftColor, config.IndexLeftColor, config.IndexRightColor,
            config.IndexRightColor, config.MiddleRightColor, config.RingRightColor,
            config.PinkyRightColor
        ];

        for (int index = 0; index < row.Count; index++)
        {
            int colorIndex = index < 5 ? index : Math.Min(index, colors.Length - 1);
            row[index].NormalBackground = enabled ? colors[colorIndex] : KeyNotPressedColor;
        }
    }

    private void NotifyAppearanceChanged()
    {
        string[] properties =
        [
            nameof(KeyboardScale), nameof(KeySize), nameof(KeyMargin), nameof(SpaceWidth), nameof(KeyCornerRadius),
            nameof(KeyBorderThickness), nameof(KeyShadowBlurRadius), nameof(KeyShadowDepth),
            nameof(KeyShadowDirection), nameof(KeyFontFamily), nameof(KeyFontWeight),
            nameof(KeyFontSize), nameof(SpaceFontSize), nameof(MarkersEnabled), nameof(MarkerMargin),
            nameof(MarkerWidth), nameof(MarkerHeight), nameof(MarkerCornerRadius), nameof(KeyPressedColor),
            nameof(KeyNotPressedColor), nameof(KeyTextColor), nameof(BorderPressedColor),
            nameof(BorderNotPressedColor), nameof(MarkerPressedColor), nameof(MarkerNotPressedColor),
            nameof(AnimationEnabled), nameof(AnimationStyle), nameof(AnimationDuration), nameof(AnimationScale)
        ];

        foreach (string property in properties)
            OnPropertyChanged(property);
    }

    private static bool IsSystemFontAvailable(string fontName) =>
        System.Windows.Media.Fonts.SystemFontFamilies.Any(font =>
            font.Source.Equals(fontName, StringComparison.OrdinalIgnoreCase));

    // 启动键盘钩子前先同步当前锁定键和修饰键，避免首次显示状态错误。
    public void InitializePhysicalState(bool capsLock, bool shiftPressed, bool ctrlPressed, bool altPressed, bool winPressed)
    {
        isCapsLock = capsLock;
        isPhysicalShiftPressed = shiftPressed;
        isCtrlPressed = ctrlPressed;
        isAltPressed = altPressed;
        isWinPressed = winPressed;
        NotifyStateChanged();
    }

    // 记录物理虚拟键状态，并刷新所有满足组合要求的屏幕按键高亮。
    public void SetPhysicalKeyState(int virtualKey, bool isKeyDown)
    {
        if (isKeyDown)
            pressedVirtualKeys.Add(virtualKey);
        else
            pressedVirtualKeys.Remove(virtualKey);

        foreach (KeyboardKeyViewModel key in allKeys)
            key.IsPressed = key.PhysicalKeys.Count > 0 && key.PhysicalKeys.All(IsPhysicalRequirementPressed);

        switch (virtualKey)
        {
            case NativeMethods.VK_SHIFT:
            case NativeMethods.VK_LSHIFT:
            case NativeMethods.VK_RSHIFT:
                if (isPhysicalShiftPressed == isKeyDown)
                    return;
                isPhysicalShiftPressed = isKeyDown;
                RefreshKeyLabels();
                break;
            case NativeMethods.VK_CONTROL:
            case NativeMethods.VK_LCONTROL:
            case NativeMethods.VK_RCONTROL:
                if (isCtrlPressed == isKeyDown)
                    return;
                isCtrlPressed = isKeyDown;
                RefreshKeyLabels();
                break;
            case NativeMethods.VK_MENU:
            case NativeMethods.VK_LMENU:
            case NativeMethods.VK_RMENU:
                if (isAltPressed == isKeyDown)
                    return;
                isAltPressed = isKeyDown;
                RefreshKeyLabels();
                break;
            case NativeMethods.VK_LWIN:
            case NativeMethods.VK_RWIN:
                if (isWinPressed == isKeyDown)
                    return;
                isWinPressed = isKeyDown;
                RefreshKeyLabels();
                break;
        }
    }

    private static string? GetKeyId(int virtualKey)
    {
        if (virtualKey is >= 0x41 and <= 0x5A)
            return $"Key{(char)virtualKey}";
        if (virtualKey is >= 0x30 and <= 0x39)
            return $"Digit{virtualKey - 0x30}";

        return virtualKey switch
        {
            0x08 => "Backspace",
            0x09 => "Tab",
            0x0D => "Enter",
            0x20 => "Space",
            0xA0 => "LeftShift",
            0xA1 => "RightShift",
            0xA2 => "LeftCtrl",
            0xA3 => "RightCtrl",
            0xA4 => "LeftAlt",
            0xA5 => "RightAlt",
            0x5B => "LeftWin",
            0x5C => "RightWin",
            0xBA => "Semicolon",
            0xBB => "Equals",
            0xBC => "Comma",
            0xBD => "Minus",
            0xBE => "Period",
            0xBF => "Slash",
            0xC0 => "Backquote",
            0xDB => "LeftBracket",
            0xDC => "Backslash",
            0xDD => "RightBracket",
            0xDE => "Quote",
            _ => null
        };
    }

    public void SetPhysicalCapsLock(bool enabled)
    {
        if (isCapsLock == enabled)
            return;

        isCapsLock = enabled;
        RefreshKeyLabels();
    }

    // 窗口隐藏或退出时释放由屏幕键盘保持的修饰键，防止系统残留按下状态。
    public void ReleaseActiveModifiers()
    {
        if (isCtrlPressed)
            keyboardInputService.SetModifier(NativeMethods.VK_CONTROL, false);
        if (isAltPressed)
            keyboardInputService.SetModifier(NativeMethods.VK_MENU, false);
        if (isWinPressed)
            keyboardInputService.SetModifier(NativeMethods.VK_LWIN, false);

        isCtrlPressed = false;
        isAltPressed = false;
        isWinPressed = false;
        isFnPressed = false;
        RefreshKeyLabels();
    }

    // 分发屏幕按键点击：修饰键维护状态，功能键发送 VK，字符键发送文本。
    private void ExecuteKey(KeyboardKeyViewModel? keyModel)
    {
        if (keyModel is null || keyModel.IsSpacer)
            return;

        string key = keyModel.InputValue;

        switch (key)
        {
            case "Shift":
            case "LShift":
            case "RShift":
                ToggleShift();
                return;
            case "Caps":
            case "CapsLock":
                ToggleCapsLock();
                return;
            case "Ctrl":
            case "LControl":
            case "RControl":
                isCtrlPressed = !isCtrlPressed;
                keyboardInputService.SetModifier(NativeMethods.VK_CONTROL, isCtrlPressed);
                RefreshKeyLabels();
                return;
            case "Alt":
            case "LAlt":
            case "RAlt":
                isAltPressed = !isAltPressed;
                keyboardInputService.SetModifier(NativeMethods.VK_MENU, isAltPressed);
                RefreshKeyLabels();
                return;
            case "Win":
                isWinPressed = !isWinPressed;
                keyboardInputService.SetModifier(NativeMethods.VK_LWIN, isWinPressed);
                RefreshKeyLabels();
                return;
            case "Fn":
                isFnPressed = !isFnPressed;
                RefreshKeyLabels();
                return;
        }

        if (TryGetVirtualKey(key, out byte virtualKey))
        {
            keyboardInputService.SendVirtualKey(virtualKey);
            return;
        }

        keyboardInputService.SendKey(key, IsShiftActive, isCapsLock, isPhysicalShiftPressed);
        if (keyModel.Kind is KeyboardKeyKind.Letter or KeyboardKeyKind.Symbol)
            ResetOnceShiftState();
    }

    private async void ToggleCapsLock()
    {
        keyboardInputService.SendVirtualKey(NativeMethods.VK_CAPITAL);
        await Task.Delay(50);
        SetPhysicalCapsLock((NativeMethods.GetKeyState(NativeMethods.VK_CAPITAL) & 0x0001) != 0);
    }

    // 单击 Shift 表示下一键有效，快速双击锁定，再次点击则关闭。
    private void ToggleShift()
    {
        DateTime now = DateTime.Now;
        if (onScreenShiftState == ShiftState.Locked)
        {
            onScreenShiftState = ShiftState.Off;
        }
        else if (onScreenShiftState == ShiftState.Once && (now - lastShiftClickTime).TotalMilliseconds < 300)
        {
            onScreenShiftState = ShiftState.Locked;
        }
        else if (onScreenShiftState == ShiftState.Once)
        {
            onScreenShiftState = ShiftState.Off;
        }
        else
        {
            onScreenShiftState = ShiftState.Once;
        }

        lastShiftClickTime = now;
        RefreshKeyLabels();
    }

    private void ResetOnceShiftState()
    {
        if (onScreenShiftState != ShiftState.Once)
            return;

        onScreenShiftState = ShiftState.Off;
        RefreshKeyLabels();
    }

    private string GetSymbolText(char symbol)
    {
        if (!reactiveShiftEnabled || !IsShiftActive)
            return symbol.ToString();
        if (customShiftMappings.TryGetValue(symbol.ToString(), out string? custom))
            return custom;
        return DefaultShiftSymbolMap.TryGetValue(symbol, out char shifted) ? shifted.ToString() : symbol.ToString();
    }

    private void NotifyStateChanged()
    {
        RefreshKeyLabels();
    }

    // 根据 Shift、CapsLock 和当前布局刷新按键标签及活动状态。
    private void RefreshKeyLabels()
    {
        foreach (KeyboardKeyViewModel key in allKeys)
        {
            key.DisplayText = key.InputValue == "Space"
                ? altLayout is null
                    ? currentLayout.Name.ToLowerInvariant()
                    : $"{currentLayout.Name.ToLowerInvariant()} ({altLayout.Name.ToLowerInvariant()})"
                : key.BaseText.Length == 1 && char.IsLetter(key.BaseText[0])
                    ? key.BaseText
                    : key.BaseText.Length == 1
                        ? GetSymbolText(key.BaseText[0])
                        : key.LabelText;
            key.IsLocked = key.InputValue is "Shift" or "LShift" or "RShift" &&
                onScreenShiftState == ShiftState.Locked;
            key.IsActive = key.InputValue switch
            {
                "Caps" => isCapsLock,
                "CapsLock" => isCapsLock,
                "Shift" or "LShift" or "RShift" => isPhysicalShiftPressed || onScreenShiftState == ShiftState.Once,
                "Ctrl" or "LControl" or "RControl" => isCtrlPressed,
                "Alt" or "LAlt" or "RAlt" => isAltPressed,
                "Win" => isWinPressed,
                "Fn" => isFnPressed,
                _ => false
            };
        }
    }

    private static KeyboardKeyViewModel Letter(string id, string value) =>
        new(id, value, value, KeyboardKeyKind.Letter);

    private static KeyboardKeyViewModel Symbol(string id, string value) =>
        new(id, value, value, KeyboardKeyKind.Symbol);

    private static KeyboardKeyViewModel Special(string id, string inputValue, string displayText) =>
        new(id, inputValue, displayText, KeyboardKeyKind.Special);

    // 从配置布局构建可变行数键盘，并在分体布局中插入不可点击的占位间隔。
    private void BuildKeyboardRows(AppConfig settings, FlowKeysConfig? userConfig)
    {
        KeyboardRows.Clear();
        allKeys.Clear();

        for (int rowIndex = 0; rowIndex < currentLayout.Keys.Count; rowIndex++)
        {
            if (!currentLayout.Full && rowIndex == 0 && !settings.ShowTopRow)
                continue;

            IReadOnlyList<string> sourceRow = currentLayout.Keys[rowIndex];
            IReadOnlyList<int> indexes = GetVisibleIndexes(sourceRow.Count, rowIndex, settings, currentLayout.Full);
            IReadOnlyList<double>? fullLayoutWidths = currentLayout.Full
                ? GetFullLayoutWidths(sourceRow, rowIndex, settings)
                : null;
            var rowKeys = new List<KeyboardKeyViewModel>();
            bool split = !currentLayout.Full &&
                settings.KeymapStyle.Equals("Split Matrix", StringComparison.OrdinalIgnoreCase);
            bool isLastRow = rowIndex == currentLayout.Keys.Count - 1;

            if (split && isLastRow && indexes.Count == 1 && sourceRow[indexes[0]] == " ")
            {
                rowKeys.Add(CreateDynamicKey(" ", rowIndex, indexes[0], settings.SpaceWidth, userConfig));
                rowKeys.Add(KeyboardKeyViewModel.Spacer(settings.LastRowSplitWidth));
                rowKeys.Add(CreateDynamicKey(" ", rowIndex, indexes[0], settings.SpaceWidth, userConfig));
            }
            else
            {
                int splitAfter = split ? (indexes.Count + 1) / 2 : -1;
                for (int visibleIndex = 0; visibleIndex < indexes.Count; visibleIndex++)
                {
                    if (visibleIndex == splitAfter)
                        rowKeys.Add(KeyboardKeyViewModel.Spacer(isLastRow ? settings.LastRowSplitWidth : settings.SplitWidth));

                    int keyIndex = indexes[visibleIndex];
                    double width = fullLayoutWidths?[keyIndex] ?? GetKeyWidth(sourceRow[keyIndex], settings, false);
                    if (settings.KeymapStyle.Equals("Staggered", StringComparison.OrdinalIgnoreCase) &&
                        rowIndex == 0 && keyIndex == sourceRow.Count - 1 && settings.ShowGraveKey)
                        width = settings.KeySize * 2 + settings.KeyPadding / 2;

                    rowKeys.Add(CreateDynamicKey(sourceRow[keyIndex], rowIndex, keyIndex, width, userConfig));
                }
            }

            allKeys.AddRange(rowKeys.Where(key => !key.IsSpacer));
            KeyboardRows.Add(new KeyboardRowViewModel(rowKeys));
        }
    }

    // 根据布局模式、顶部数字行和六列设置决定当前行参与渲染的按键索引。
    private static IReadOnlyList<int> GetVisibleIndexes(
        int keyCount,
        int rowIndex,
        AppConfig settings,
        bool fullLayout)
    {
        var indexes = Enumerable.Range(0, keyCount).ToList();
        if (fullLayout)
            return indexes;

        bool splitSixColumnTopRow = rowIndex == 0 && settings.Use6ColumnLayout &&
            settings.KeymapStyle.Equals("Split Matrix", StringComparison.OrdinalIgnoreCase);
        if (rowIndex == 0 && !settings.ShowGraveKey && !splitSixColumnTopRow && indexes.Count > 0)
            indexes.RemoveAt(0);

        if (settings.KeymapStyle.Equals("Staggered", StringComparison.OrdinalIgnoreCase))
            return indexes;

        int maximumColumns = settings.Use6ColumnLayout ? 12 : 10;
        if (rowIndex == 0)
            maximumColumns += settings.ShowGraveKey ? 1 : 0;
        return indexes.Take(maximumColumns).ToArray();
    }

    // 完整键盘预设按常见 60% 键盘比例加宽控制键，普通布局仍沿用统一键宽。
    private static double GetKeyWidth(string token, AppConfig settings, bool fullLayout)
    {
        string key = NormalizeKeyName(token);
        if (key == "Space")
            return settings.SpaceWidth;
        if (!fullLayout)
            return settings.KeySize;

        double keySize = settings.KeySize;
        return key switch
        {
            "Backspace" => keySize * 2,
            "Tab" => keySize * 1.5,
            "CapsLock" => keySize * 1.75,
            "Enter" => keySize * 2.25,
            "LShift" => keySize * 2.25,
            "RShift" => keySize * 2.75,
            "LControl" or "RControl" or "LAlt" or "RAlt" or "Win" or "Fn" => keySize * 1.25,
            _ => keySize
        };
    }

    // 以数字行为统一目标宽度，并把各行差值分配给该行的控制键。
    private static IReadOnlyList<double> GetFullLayoutWidths(
        IReadOnlyList<string> row,
        int rowIndex,
        AppConfig settings)
    {
        var widths = row.Select(token => GetKeyWidth(token, settings, true)).ToArray();
        double targetOuterWidth = settings.KeySize * 15 + settings.KeyPadding * 28;
        double currentOuterWidth = widths.Sum() + settings.KeyPadding * 2 * row.Count;
        double difference = targetOuterWidth - currentOuterWidth;

        if (Math.Abs(difference) < 0.001 || widths.Length == 0)
            return widths;

        int[] expandableIndexes = rowIndex switch
        {
            0 => Enumerable.Range(0, widths.Length).ToArray(),
            2 or 3 or 4 => [0, widths.Length - 1],
            5 => [Array.FindIndex(row.ToArray(), token => NormalizeKeyName(token) == "Space")],
            _ => []
        };
        expandableIndexes = expandableIndexes.Where(index => index >= 0).Distinct().ToArray();
        if (expandableIndexes.Length == 0)
            return widths;

        double adjustment = difference / expandableIndexes.Length;
        foreach (int index in expandableIndexes)
            widths[index] = Math.Max(settings.KeySize, widths[index] + adjustment);

        return widths;
    }

    // 创建动态按键，同时解析外语布局的物理位置、自定义别名和备用字符。
    private KeyboardKeyViewModel CreateDynamicKey(
        string token,
        int rowIndex,
        int keyIndex,
        double width,
        FlowKeysConfig? userConfig)
    {
        string physicalToken = token;
        if (currentLayout.Foreign &&
            rowIndex < KeyboardLayoutCatalog.QwertyForeign.Keys.Count &&
            keyIndex < KeyboardLayoutCatalog.QwertyForeign.Keys[rowIndex].Count)
            physicalToken = KeyboardLayoutCatalog.QwertyForeign.Keys[rowIndex][keyIndex];

        IReadOnlyList<string> physicalKeys = ResolvePhysicalKeys(physicalToken, userConfig);
        string inputValue = NormalizeKeyName(token);
        KeyboardKeyKind kind = inputValue.Length == 1 && char.IsLetter(inputValue[0])
            ? KeyboardKeyKind.Letter
            : IsSpecialKey(inputValue) ? KeyboardKeyKind.Special : KeyboardKeyKind.Symbol;
        bool marker = rowIndex == 2 && (keyIndex == 3 || keyIndex == (currentLayout.Wide ? 7 : 6));
        string labelText = currentLayout.Full ? GetFullLayoutLabel(inputValue) : token;
        TextAlignment labelAlignment = currentLayout.Full
            ? GetFullLayoutLabelAlignment(keyIndex, currentLayout.Keys[rowIndex].Count)
            : TextAlignment.Center;
        var key = new KeyboardKeyViewModel(
            $"R{rowIndex}K{keyIndex}", inputValue, token, kind, width, physicalKeys, marker,
            labelText, labelAlignment)
        {
            SecondaryText = GetAltKey(rowIndex, keyIndex)
        };
        return key;
    }

    private static string GetFullLayoutLabel(string inputValue) => inputValue switch
    {
        "Escape" => "Esc",
        "Backspace" => "Back",
        "CapsLock" => "Caps",
        "LShift" or "RShift" => "Shift",
        "LControl" or "RControl" => "Ctrl",
        "LAlt" or "RAlt" => "Alt",
        _ => inputValue
    };

    // 完整布局两侧功能键按文字边缘对齐，内部按键继续居中显示。
    private static TextAlignment GetFullLayoutLabelAlignment(int keyIndex, int keyCount)
    {
        if (keyIndex == 0)
            return TextAlignment.Left;
        if (keyIndex == keyCount - 1)
            return TextAlignment.Right;
        return TextAlignment.Center;
    }

    private string GetAltKey(int rowIndex, int keyIndex) =>
        altLayout is not null && rowIndex < altLayout.Keys.Count && keyIndex < altLayout.Keys[rowIndex].Count
            ? altLayout.Keys[rowIndex][keyIndex]
            : string.Empty;

    // 将高级配置中的别名或自定义键码转换为物理按键匹配条件。
    private static IReadOnlyList<string> ResolvePhysicalKeys(string token, FlowKeysConfig? userConfig)
    {
        if (userConfig?.CustomAliases.TryGetValue(token, out List<string>? aliasKeys) == true)
            return aliasKeys.Select(NormalizeAliasRequirement).ToArray();
        if (userConfig?.CustomKeys.KeyCodeShiftMap.TryGetValue(token, out int shiftedCode) == true)
            return ["Shift", $"VK:{shiftedCode}"];
        if (userConfig?.CustomKeys.KeyCodeMap.TryGetValue(token, out int code) == true)
            return [$"VK:{code}"];

        string normalized = NormalizeKeyName(token);
        return string.IsNullOrEmpty(normalized) ? [] : [normalized];
    }

    private bool IsPhysicalRequirementPressed(string requirement)
    {
        if (requirement.StartsWith("VK:", StringComparison.Ordinal) &&
            int.TryParse(requirement.AsSpan(3), out int virtualKey))
            return pressedVirtualKeys.Contains(virtualKey);

        return requirement switch
        {
            "Shift" => pressedVirtualKeys.Any(key => key is NativeMethods.VK_SHIFT or NativeMethods.VK_LSHIFT or NativeMethods.VK_RSHIFT),
            "Control" => pressedVirtualKeys.Any(key => key is NativeMethods.VK_CONTROL or NativeMethods.VK_LCONTROL or NativeMethods.VK_RCONTROL),
            "Alt" => pressedVirtualKeys.Any(key => key is NativeMethods.VK_MENU or NativeMethods.VK_LMENU or NativeMethods.VK_RMENU),
            "Win" => pressedVirtualKeys.Any(key => key is NativeMethods.VK_LWIN or NativeMethods.VK_RWIN),
            _ => pressedVirtualKeys.Any(key => GetCanonicalKeyName(key).Equals(requirement, StringComparison.OrdinalIgnoreCase))
        };
    }

    // 把 Win32 虚拟键码统一转换为高级配置使用的可读键名。
    public static string GetCanonicalKeyName(int virtualKey)
    {
        if (virtualKey is >= 0x41 and <= 0x5A)
            return ((char)virtualKey).ToString();
        if (virtualKey is >= 0x30 and <= 0x39)
            return (virtualKey - 0x30).ToString();
        if (virtualKey is >= 0x70 and <= 0x87)
            return $"F{virtualKey - 0x6F}";

        return virtualKey switch
        {
            0x08 => "Backspace", 0x09 => "Tab", 0x0D => "Enter", 0x13 => "Pause", 0x14 => "CapsLock",
            0x1B => "Escape", 0x20 => "Space",
            0x21 => "PageUp", 0x22 => "PageDown", 0x23 => "End", 0x24 => "Home",
            0x25 => "Left", 0x26 => "Up", 0x27 => "Right", 0x28 => "Down",
            0x2C => "PrintScreen", 0x2D => "Insert", 0x2E => "Delete",
            0x5D => "Apps", 0x90 => "NumLock", 0x91 => "ScrollLock",
            0xAD => "Mute", 0xAE => "VolumeDown", 0xAF => "VolumeUp",
            0xB0 => "NextTrack", 0xB1 => "PrevTrack", 0xB2 => "Stop", 0xB3 => "PlayPause",
            0xA6 => "BrowserBack", 0xA7 => "BrowserForward", 0xA8 => "BrowserRefresh",
            0xA9 => "BrowserStop", 0xAA => "BrowserSearch", 0xAB => "BrowserFavorites", 0xAC => "BrowserHome",
            0x10 => "Shift", 0x11 => "Control", 0x12 => "Alt",
            0xA0 => "LShift", 0xA1 => "RShift", 0xA2 => "LControl", 0xA3 => "RControl",
            0xA4 => "LAlt", 0xA5 => "RAlt", 0x5B or 0x5C => "Win",
            0xBA => ";", 0xBB => "=", 0xBC => ",", 0xBD => "-", 0xBE => ".",
            0xBF => "/", 0xC0 => "`", 0xDB => "[", 0xDC => "\\", 0xDD => "]", 0xDE => "'",
            _ => $"VK:{virtualKey}"
        };
    }

    // 规范化常见布局缩写，使显示、输入和物理匹配使用同一套名称。
    public static string NormalizeKeyName(string key)
    {
        if (string.IsNullOrEmpty(key))
            return string.Empty;
        if (KeyAliases.TryGetValue(key, out string? normalized))
            return normalized;
        return key.Length == 1 && char.IsLetter(key[0]) ? key.ToUpperInvariant() : key;
    }

    private static string NormalizeAliasRequirement(string key) => key.ToUpperInvariant() switch
    {
        "CONTROL" or "CTRL" => "Control",
        "SHIFT" => "Shift",
        "ALT" => "Alt",
        "WIN" => "Win",
        _ => NormalizeKeyName(key)
    };

    private static bool IsSpecialKey(string key) => key is
        "Backspace" or "Tab" or "Enter" or "Space" or "Escape" or "Delete" or "Insert" or
        "Home" or "End" or "PageUp" or "PageDown" or "Left" or "Right" or "Up" or "Down" or
        "CapsLock" or "LShift" or "RShift" or "LControl" or "RControl" or "LAlt" or "RAlt" or "Win" or "Fn";

    private static bool TryGetVirtualKey(string key, out byte virtualKey)
    {
        if (key.Length is 2 or 3 && key[0] == 'F' &&
            int.TryParse(key.AsSpan(1), out int functionNumber) && functionNumber is >= 1 and <= 24)
        {
            virtualKey = (byte)(0x6F + functionNumber);
            return true;
        }

        virtualKey = key switch
        {
            "Backspace" => 0x08, "Tab" => 0x09, "Enter" => 0x0D, "Escape" => 0x1B,
            "Space" => 0x20, "PageUp" => 0x21, "PageDown" => 0x22, "End" => 0x23,
            "Home" => 0x24, "Left" => 0x25, "Up" => 0x26, "Right" => 0x27,
            "Down" => 0x28, "PrintScreen" => 0x2C, "Insert" => 0x2D, "Delete" => 0x2E,
            "Apps" => 0x5D, "NumLock" => 0x90, "ScrollLock" => 0x91,
            "BrowserBack" => 0xA6, "BrowserForward" => 0xA7, "BrowserRefresh" => 0xA8,
            "BrowserStop" => 0xA9, "BrowserSearch" => 0xAA, "BrowserFavorites" => 0xAB,
            "BrowserHome" => 0xAC, "Mute" => 0xAD, "VolumeDown" => 0xAE, "VolumeUp" => 0xAF,
            "NextTrack" => 0xB0, "PrevTrack" => 0xB1, "Stop" => 0xB2, "PlayPause" => 0xB3,
            _ => 0
        };
        return virtualKey != 0;
    }

    private string GetFingerColor(KeyboardKeyViewModel key)
    {
        int keyIndex = int.TryParse(key.Id[(key.Id.LastIndexOf('K') + 1)..], out int parsed) ? parsed : -1;
        string[] colors =
        [
            config.PinkyLeftColor, config.RingLeftColor, config.MiddleLeftColor,
            config.IndexLeftColor, config.IndexLeftColor, config.IndexRightColor,
            config.IndexRightColor, config.MiddleRightColor, config.RingRightColor,
            config.PinkyRightColor, config.PinkyRightColor, config.PinkyRightColor
        ];
        return keyIndex >= 0 && keyIndex < colors.Length ? colors[keyIndex] : KeyNotPressedColor;
    }

    private static readonly IReadOnlyDictionary<string, string> KeyAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSPC"] = "Backspace", ["BS"] = "Backspace", ["BKSP"] = "Backspace", ["⌫"] = "Backspace",
            ["ENT"] = "Enter", ["RETURN"] = "Enter", ["RET"] = "Enter", ["⏎"] = "Enter",
            ["TAB"] = "Tab", ["SPC"] = "Space", ["SPACE"] = "Space", [" "] = "Space",
            ["ESC"] = "Escape", ["DEL"] = "Delete", ["INS"] = "Insert",
            ["PRTSC"] = "PrintScreen", ["PRTSCRN"] = "PrintScreen", ["PRTSCR"] = "PrintScreen",
            ["CAPS"] = "CapsLock", ["PGUP"] = "PageUp", ["PGDN"] = "PageDown",
            ["PAUSE"] = "Pause", ["MENU"] = "Apps", ["APPS"] = "Apps",
            ["NLK"] = "NumLock", ["NLCK"] = "NumLock", ["SLCK"] = "ScrollLock", ["SCRLCK"] = "ScrollLock",
            ["MUTE"] = "Mute", ["VOLDN"] = "VolumeDown", ["VOL-"] = "VolumeDown",
            ["VOLUP"] = "VolumeUp", ["VOL+"] = "VolumeUp", ["NEXT"] = "NextTrack",
            ["PREV"] = "PrevTrack", ["PLAY"] = "PlayPause",
            ["LEFT"] = "Left", ["←"] = "Left", ["RIGHT"] = "Right", ["→"] = "Right",
            ["UP"] = "Up", ["↑"] = "Up", ["DOWN"] = "Down", ["↓"] = "Down",
            ["LSFT"] = "LShift", ["LSHIFT"] = "LShift", ["SHIFT"] = "LShift",
            ["RSFT"] = "RShift", ["RSHIFT"] = "RShift",
            ["LCTL"] = "LControl", ["LCTRL"] = "LControl", ["CTRL"] = "LControl", ["CONTROL"] = "LControl",
            ["RCTL"] = "RControl", ["RCTRL"] = "RControl",
            ["LALT"] = "LAlt", ["ALT"] = "LAlt", ["RALT"] = "RAlt", ["WIN"] = "Win"
        };

}
