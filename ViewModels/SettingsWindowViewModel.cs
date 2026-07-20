using System.Windows.Input;
using FlowKeys.Infrastructure;
using FlowKeys.Models;
using FlowKeys.Services;

namespace FlowKeys.ViewModels;

/// <summary>设置窗口的数据模型，负责实时预览、输入验证和最终配置保存。</summary>
public sealed class SettingsWindowViewModel : ObservableObject
{
    private readonly AppConfig config;
    private readonly IConfigService configService;
    private readonly FlowKeysConfigService flowKeysConfigService;
    private readonly StartupService startupService = new();
    private bool launchAtStartup;
    private bool hideAtStartup;
    private bool ctrl;
    private bool shift;
    private bool alt;
    private bool win;
    private bool hotkeysEnabled;
    private bool primaryHotkeyEnabled;
    private bool autoHideEnabled;
    private bool clickThrough;
    private double autoHideDelaySeconds;
    private double windowOpacityPercent;
    private string selectedLayoutName;
    private string selectedAltLayoutName;
    private bool showAltLayout;
    private bool learningModeEnabled;
    private bool reactiveShiftEnabled;
    private bool useUserLayouts;
    private bool kanataEnabled;
    private bool hideOnDefaultLayer;
    private bool keyboardFollowsMouse;
    private bool rememberWindowPosition;
    private string keymapStyle;
    private bool showTopRow;
    private bool showGraveKey;
    private bool use6ColumnLayout;
    private double splitWidth;
    private double lastRowSplitWidth;
    private double keyboardScalePercent;
    private double keySize;
    private double keyPadding;
    private double spaceWidth;
    private double keyBorderRadius;
    private double keyBorderThickness;
    private double keyShadowBlurRadius;
    private double keyShadowOffsetX;
    private double keyShadowOffsetY;
    private string fontFamily;
    private string fontWeight;
    private double keyFontSize;
    private double spaceFontSize;
    private bool markersEnabled;
    private double markerOffset;
    private double markerWidth;
    private double markerHeight;
    private double markerBorderRadius;
    private string keyPressedColor;
    private string keyNotPressedColor;
    private string markerPressedColor;
    private string markerNotPressedColor;
    private string keyTextColor;
    private string borderPressedColor;
    private string borderNotPressedColor;
    private bool animationEnabled;
    private string animationStyle;
    private double animationDuration;
    private double animationScale;
    private string pinkyLeftColor;
    private string ringLeftColor;
    private string middleLeftColor;
    private string indexLeftColor;
    private string indexRightColor;
    private string middleRightColor;
    private string ringRightColor;
    private string pinkyRightColor;
    private KeyOption? selectedKey;
    private string validationMessage = "提示: 至少需要选择一个修饰键";
    private string logText = string.Empty;
    private bool suppressFullPreview;

    public SettingsWindowViewModel(
        AppConfig config,
        IConfigService configService,
        FlowKeysConfigService flowKeysConfigService)
    {
        this.config = config;
        this.configService = configService;
        this.flowKeysConfigService = flowKeysConfigService;

        // 使用独立字段编辑配置，使设置窗口取消时可以由主窗口恢复原始值。
        launchAtStartup = config.LaunchAtStartup;
        hideAtStartup = config.HideAtStartup;
        ctrl = config.Hotkey.Ctrl;
        shift = config.Hotkey.Shift;
        alt = config.Hotkey.Alt;
        win = config.Hotkey.Win;
        hotkeysEnabled = config.HotkeysEnabled;
        primaryHotkeyEnabled = config.Hotkey.Enabled;
        clickThrough = config.ClickThrough;
        autoHideEnabled = config.AutoHideEnabled && !clickThrough;
        autoHideDelaySeconds = config.AutoHideDelaySeconds;
        windowOpacityPercent = config.WindowOpacity * 100;
        selectedLayoutName = config.KeyboardLayoutName;
        selectedAltLayoutName = config.AltLayoutName;
        showAltLayout = config.ShowAltLayout;
        learningModeEnabled = config.LearningModeEnabled;
        reactiveShiftEnabled = config.ReactiveShiftEnabled;
        useUserLayouts = config.UseUserLayouts;
        kanataEnabled = config.KanataEnabled;
        hideOnDefaultLayer = config.HideOnDefaultLayer;
        keyboardFollowsMouse = config.KeyboardFollowsMouse;
        rememberWindowPosition = config.RememberWindowPosition;
        keymapStyle = config.KeymapStyle;
        showTopRow = config.ShowTopRow;
        showGraveKey = config.ShowGraveKey;
        use6ColumnLayout = config.Use6ColumnLayout;
        splitWidth = config.SplitWidth;
        lastRowSplitWidth = config.LastRowSplitWidth;
        keyboardScalePercent = config.KeyboardScale * 100;
        keySize = config.KeySize;
        keyPadding = config.KeyPadding;
        spaceWidth = config.SpaceWidth;
        keyBorderRadius = config.KeyBorderRadius;
        keyBorderThickness = config.KeyBorderThickness;
        keyShadowBlurRadius = config.KeyShadowBlurRadius;
        keyShadowOffsetX = config.KeyShadowOffsetX;
        keyShadowOffsetY = config.KeyShadowOffsetY;
        fontFamily = config.FontFamily;
        fontWeight = config.FontWeight;
        keyFontSize = config.KeyFontSize;
        spaceFontSize = config.SpaceFontSize;
        markersEnabled = config.MarkersEnabled;
        markerOffset = config.MarkerOffset;
        markerWidth = config.MarkerWidth;
        markerHeight = config.MarkerHeight;
        markerBorderRadius = config.MarkerBorderRadius;
        keyPressedColor = config.KeyPressedColor;
        keyNotPressedColor = CssColor.Normalize(config.KeyNotPressedColor, CssColor.DefaultKeyBackground);
        markerPressedColor = config.MarkerPressedColor;
        markerNotPressedColor = config.MarkerNotPressedColor;
        keyTextColor = CssColor.Normalize(config.KeyTextColor, CssColor.DefaultKeyText);
        borderPressedColor = config.BorderPressedColor;
        borderNotPressedColor = config.BorderNotPressedColor;
        animationEnabled = config.AnimationEnabled;
        animationStyle = config.AnimationStyle;
        animationDuration = config.AnimationDuration;
        animationScale = config.AnimationScale;
        pinkyLeftColor = config.PinkyLeftColor;
        ringLeftColor = config.RingLeftColor;
        middleLeftColor = config.MiddleLeftColor;
        indexLeftColor = config.IndexLeftColor;
        indexRightColor = config.IndexRightColor;
        middleRightColor = config.MiddleRightColor;
        ringRightColor = config.RingRightColor;
        pinkyRightColor = config.PinkyRightColor;

        AvailableKeys = CreateAvailableKeys();
        AdditionalHotkeys =
        [
            new("切换自动隐藏", config.AutoHideHotkey, AvailableKeys),
            new("切换观察模式", config.ClickThroughHotkey, AvailableKeys),
            new("显示/隐藏顶部数字行", config.TopRowHotkey, AvailableKeys),
            new("打开设置", config.SettingsHotkey, AvailableKeys),
            new("提高透明度", config.IncreaseOpacityHotkey, AvailableKeys),
            new("降低透明度", config.DecreaseOpacityHotkey, AvailableKeys)
        ];
        AvailableLayouts = KeyboardLayoutCatalog.BuiltIn
            .Select(layout => layout.Name)
            .Concat(flowKeysConfigService.Load().UserLayouts.Select(layout => layout.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        selectedKey = AvailableKeys.FirstOrDefault(option => option.Key == config.Hotkey.Key)
            ?? AvailableKeys.First(option => option.Key == Key.K);

        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => RequestClose?.Invoke(false));
        OpenConfigCommand = new RelayCommand(flowKeysConfigService.Open);
        ReloadConfigCommand = new RelayCommand(() => ReloadConfigRequested?.Invoke());
        PickColorCommand = new RelayCommand<string>(PickColor);
        ResetLearningColorsCommand = new RelayCommand(ResetLearningColors);
        RefreshLogsCommand = new RelayCommand(RefreshLogs);
        OpenLogCommand = new RelayCommand(AppLogger.OpenLogFile);
        RefreshLogs();
    }

    public event Action<bool>? RequestClose;
    public event Action<SettingsWindowViewModel>? PreviewChanged;
    public event Action<string, string>? ColorPreviewChanged;
    public event Action? ReloadConfigRequested;

    public IReadOnlyList<KeyOption> AvailableKeys { get; }
    public IReadOnlyList<HotkeyBindingViewModel> AdditionalHotkeys { get; }
    public IReadOnlyList<string> AvailableLayouts { get; }
    public IReadOnlyList<string> AvailableFontFamilies { get; } =
    [
        "DM Mono", "Cascadia Code", "Cascadia Mono", "Consolas", "Courier New",
        "Fira Code", "Hack", "IBM Plex Mono", "Inconsolata", "JetBrains Mono",
        "Manrope", "Noto Sans", "Roboto Mono", "Segoe UI", "Source Code Pro", "Ubuntu Mono"
    ];
    public IReadOnlyList<string> AvailableFontWeights { get; } =
    ["Thin", "ExtraLight", "Light", "Normal", "Medium", "SemiBold", "Bold", "ExtraBold", "Black"];
    public IReadOnlyList<string> AvailableAnimationStyles { get; } = ["Depress", "Raise", "Grow", "Shrink"];
    public IReadOnlyList<string> AvailableKeymapStyles { get; } = ["Staggered", "Matrix", "Split Matrix"];
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand OpenConfigCommand { get; }
    public ICommand ReloadConfigCommand { get; }
    public ICommand PickColorCommand { get; }
    public ICommand ResetLearningColorsCommand { get; }
    public ICommand RefreshLogsCommand { get; }
    public ICommand OpenLogCommand { get; }

    public bool Ctrl { get => ctrl; set => SetProperty(ref ctrl, value); }
    public bool Shift { get => shift; set => SetProperty(ref shift, value); }
    public bool Alt { get => alt; set => SetProperty(ref alt, value); }
    public bool Win { get => win; set => SetProperty(ref win, value); }
    public bool HotkeysEnabled { get => hotkeysEnabled; set => SetProperty(ref hotkeysEnabled, value); }
    public bool PrimaryHotkeyEnabled { get => primaryHotkeyEnabled; set => SetProperty(ref primaryHotkeyEnabled, value); }
    public bool LaunchAtStartup { get => launchAtStartup; set => SetProperty(ref launchAtStartup, value); }
    public bool HideAtStartup { get => hideAtStartup; set => SetProperty(ref hideAtStartup, value); }
    public bool AutoHideEnabled
    {
        get => autoHideEnabled;
        set
        {
            if (!SetProperty(ref autoHideEnabled, value))
                return;

            if (value && clickThrough)
            {
                clickThrough = false;
                OnPropertyChanged(nameof(ClickThrough));
            }

            OnPropertyChanged(nameof(CanEnableAutoHide));
            PreviewChanged?.Invoke(this);
        }
    }

    public bool ClickThrough
    {
        get => clickThrough;
        set
        {
            if (!SetProperty(ref clickThrough, value))
                return;

            // 鼠标穿透优先：开启时立即取消自动隐藏；关闭后允许用户重新开启。
            if (value && autoHideEnabled)
            {
                autoHideEnabled = false;
                OnPropertyChanged(nameof(AutoHideEnabled));
            }

            OnPropertyChanged(nameof(CanEnableAutoHide));
            PreviewChanged?.Invoke(this);
        }
    }

    public bool CanEnableAutoHide => !ClickThrough;
    public double AutoHideDelaySeconds
    {
        get => autoHideDelaySeconds;
        set
        {
            if (SetProperty(ref autoHideDelaySeconds, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public double WindowOpacityPercent
    {
        get => windowOpacityPercent;
        set
        {
            if (SetProperty(ref windowOpacityPercent, value))
                PreviewChanged?.Invoke(this);
        }
    }
    public KeyOption? SelectedKey { get => selectedKey; set => SetProperty(ref selectedKey, value); }
    public string SelectedLayoutName
    {
        get => selectedLayoutName;
        set
        {
            if (SetProperty(ref selectedLayoutName, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public string SelectedAltLayoutName
    {
        get => selectedAltLayoutName;
        set
        {
            if (SetProperty(ref selectedAltLayoutName, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public bool ShowAltLayout
    {
        get => showAltLayout;
        set
        {
            if (SetProperty(ref showAltLayout, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public bool LearningModeEnabled
    {
        get => learningModeEnabled;
        set
        {
            if (SetProperty(ref learningModeEnabled, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public bool ReactiveShiftEnabled
    {
        get => reactiveShiftEnabled;
        set
        {
            if (SetProperty(ref reactiveShiftEnabled, value))
                PreviewChanged?.Invoke(this);
        }
    }
    public bool UseUserLayouts
    {
        get => useUserLayouts;
        set
        {
            if (SetProperty(ref useUserLayouts, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public bool KanataEnabled
    {
        get => kanataEnabled;
        set
        {
            if (SetProperty(ref kanataEnabled, value))
                PreviewChanged?.Invoke(this);
        }
    }

    public bool HideOnDefaultLayer { get => hideOnDefaultLayer; set => SetPreview(ref hideOnDefaultLayer, value); }
    public bool KeyboardFollowsMouse { get => keyboardFollowsMouse; set => SetPreview(ref keyboardFollowsMouse, value); }
    public bool RememberWindowPosition { get => rememberWindowPosition; set => SetPreview(ref rememberWindowPosition, value); }

    public string KeymapStyle
    {
        get => keymapStyle;
        set
        {
            if (SetPreview(ref keymapStyle, value))
                OnPropertyChanged(nameof(IsSplitMatrix));
        }
    }
    public bool ShowTopRow { get => showTopRow; set => SetPreview(ref showTopRow, value); }
    public bool ShowGraveKey { get => showGraveKey; set => SetPreview(ref showGraveKey, value); }
    public bool Use6ColumnLayout { get => use6ColumnLayout; set => SetPreview(ref use6ColumnLayout, value); }
    public double SplitWidth { get => splitWidth; set => SetPreview(ref splitWidth, value); }
    public double LastRowSplitWidth { get => lastRowSplitWidth; set => SetPreview(ref lastRowSplitWidth, value); }
    public double KeyboardScalePercent { get => keyboardScalePercent; set => SetPreview(ref keyboardScalePercent, value); }
    public bool IsSplitMatrix => KeymapStyle.Equals("Split Matrix", StringComparison.OrdinalIgnoreCase);

    public double KeySize { get => keySize; set => SetPreview(ref keySize, value); }
    public double KeyPadding { get => keyPadding; set => SetPreview(ref keyPadding, value); }
    public double SpaceWidth { get => spaceWidth; set => SetPreview(ref spaceWidth, value); }
    public double KeyBorderRadius { get => keyBorderRadius; set => SetPreview(ref keyBorderRadius, value); }
    public double KeyBorderThickness { get => keyBorderThickness; set => SetPreview(ref keyBorderThickness, value); }
    public double KeyShadowBlurRadius { get => keyShadowBlurRadius; set => SetPreview(ref keyShadowBlurRadius, value); }
    public double KeyShadowOffsetX { get => keyShadowOffsetX; set => SetPreview(ref keyShadowOffsetX, value); }
    public double KeyShadowOffsetY { get => keyShadowOffsetY; set => SetPreview(ref keyShadowOffsetY, value); }
    public string FontFamily { get => fontFamily; set => SetPreview(ref fontFamily, value); }
    public string FontWeight { get => fontWeight; set => SetPreview(ref fontWeight, value); }
    public double KeyFontSize { get => keyFontSize; set => SetPreview(ref keyFontSize, value); }
    public double SpaceFontSize { get => spaceFontSize; set => SetPreview(ref spaceFontSize, value); }
    public bool MarkersEnabled { get => markersEnabled; set => SetPreview(ref markersEnabled, value); }
    public double MarkerOffset { get => markerOffset; set => SetPreview(ref markerOffset, value); }
    public double MarkerWidth { get => markerWidth; set => SetPreview(ref markerWidth, value); }
    public double MarkerHeight { get => markerHeight; set => SetPreview(ref markerHeight, value); }
    public double MarkerBorderRadius { get => markerBorderRadius; set => SetPreview(ref markerBorderRadius, value); }
    public string KeyPressedColor { get => keyPressedColor; set => SetPreview(ref keyPressedColor, value); }
    public string KeyNotPressedColor
    {
        get => keyNotPressedColor;
        set
        {
            string normalized = CssColor.Normalize(value, CssColor.DefaultKeyBackground);
            if (SetPreview(ref keyNotPressedColor, normalized))
            {
                OnPropertyChanged(nameof(KeyNotPressedOpacityPercent));
                OnPropertyChanged(nameof(KeyNotPressedColorPreview));
            }
        }
    }
    public string KeyNotPressedColorPreview =>
        CssColor.ToWpf(KeyNotPressedColor, CssColor.DefaultKeyBackground);
    public double KeyNotPressedOpacityPercent
    {
        get => CssColor.GetAlpha(KeyNotPressedColor, CssColor.DefaultKeyBackground) / 255d * 100;
        set
        {
            byte alpha = (byte)Math.Round(Math.Clamp(value, 0, 100) / 100 * 255);
            PreviewColor(
                nameof(KeyNotPressedColor),
                CssColor.WithAlpha(KeyNotPressedColor, alpha, CssColor.DefaultKeyBackground));
        }
    }
    public string MarkerPressedColor { get => markerPressedColor; set => SetPreview(ref markerPressedColor, value); }
    public string MarkerNotPressedColor { get => markerNotPressedColor; set => SetPreview(ref markerNotPressedColor, value); }
    public string KeyTextColor
    {
        get => keyTextColor;
        set
        {
            string normalized = CssColor.Normalize(value, CssColor.DefaultKeyText);
            if (SetPreview(ref keyTextColor, normalized))
            {
                OnPropertyChanged(nameof(KeyTextOpacityPercent));
                OnPropertyChanged(nameof(KeyTextColorPreview));
            }
        }
    }
    public string KeyTextColorPreview => CssColor.ToWpf(KeyTextColor, CssColor.DefaultKeyText);
    public double KeyTextOpacityPercent
    {
        get => CssColor.GetAlpha(KeyTextColor, CssColor.DefaultKeyText) / 255d * 100;
        set
        {
            byte alpha = (byte)Math.Round(Math.Clamp(value, 0, 100) / 100 * 255);
            PreviewColor(
                nameof(KeyTextColor),
                CssColor.WithAlpha(KeyTextColor, alpha, CssColor.DefaultKeyText));
        }
    }
    public string BorderPressedColor { get => borderPressedColor; set => SetPreview(ref borderPressedColor, value); }
    public string BorderNotPressedColor { get => borderNotPressedColor; set => SetPreview(ref borderNotPressedColor, value); }
    public bool AnimationEnabled { get => animationEnabled; set => SetPreview(ref animationEnabled, value); }
    public string AnimationStyle { get => animationStyle; set => SetPreview(ref animationStyle, value); }
    public double AnimationDuration { get => animationDuration; set => SetPreview(ref animationDuration, value); }
    public double AnimationScale { get => animationScale; set => SetPreview(ref animationScale, value); }
    public string PinkyLeftColor { get => pinkyLeftColor; set => SetPreview(ref pinkyLeftColor, value); }
    public string RingLeftColor { get => ringLeftColor; set => SetPreview(ref ringLeftColor, value); }
    public string MiddleLeftColor { get => middleLeftColor; set => SetPreview(ref middleLeftColor, value); }
    public string IndexLeftColor { get => indexLeftColor; set => SetPreview(ref indexLeftColor, value); }
    public string IndexRightColor { get => indexRightColor; set => SetPreview(ref indexRightColor, value); }
    public string MiddleRightColor { get => middleRightColor; set => SetPreview(ref middleRightColor, value); }
    public string RingRightColor { get => ringRightColor; set => SetPreview(ref ringRightColor, value); }
    public string PinkyRightColor { get => pinkyRightColor; set => SetPreview(ref pinkyRightColor, value); }

    public string ValidationMessage { get => validationMessage; private set => SetProperty(ref validationMessage, value); }
    public string LogText { get => logText; private set => SetProperty(ref logText, value); }

    private void RefreshLogs() => LogText = AppLogger.GetText();

    // 大多数外观属性通过此入口触发主窗口实时预览。
    private bool SetPreview<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        if (!SetProperty(ref field, value, propertyName))
            return false;

        if (!suppressFullPreview)
            PreviewChanged?.Invoke(this);
        return true;
    }

    // 先验证快捷键和开机启动，再限制数值边界并一次性保存全部设置。
    private void Save()
    {
        if (HotkeysEnabled && PrimaryHotkeyEnabled && !Ctrl && !Shift && !Alt && !Win)
        {
            ValidationMessage = "请至少选择一个修饰键";
            return;
        }

        if (SelectedKey is null)
        {
            ValidationMessage = "请选择一个按键";
            return;
        }

        if (HotkeysEnabled && AdditionalHotkeys.Any(hotkey =>
                hotkey.Enabled && !hotkey.Ctrl && !hotkey.Shift && !hotkey.Alt && !hotkey.Win))
        {
            ValidationMessage = "每个启用的快捷键至少需要一个修饰键";
            return;
        }

        IEnumerable<string> hotkeySignatures = AdditionalHotkeys
            .Where(hotkey => HotkeysEnabled && hotkey.Enabled)
            .Select(hotkey => hotkey.GetSignature());
        if (HotkeysEnabled && PrimaryHotkeyEnabled)
            hotkeySignatures = hotkeySignatures.Append(GetHotkeySignature(Ctrl, Shift, Alt, Win, SelectedKey.Key));
        if (hotkeySignatures.GroupBy(signature => signature).Any(group => group.Count() > 1))
        {
            ValidationMessage = "全局快捷键不能使用重复组合";
            return;
        }

        if (LaunchAtStartup != config.LaunchAtStartup && !startupService.SetEnabled(LaunchAtStartup))
        {
            ValidationMessage = "更新开机启动设置失败";
            return;
        }

        config.LaunchAtStartup = LaunchAtStartup;
        config.HideAtStartup = HideAtStartup;
        config.HotkeysEnabled = HotkeysEnabled;
        config.Hotkey.Enabled = PrimaryHotkeyEnabled;
        config.Hotkey.Ctrl = Ctrl;
        config.Hotkey.Shift = Shift;
        config.Hotkey.Alt = Alt;
        config.Hotkey.Win = Win;
        config.Hotkey.Key = SelectedKey.Key;
        AdditionalHotkeys[0].ApplyTo(config.AutoHideHotkey);
        AdditionalHotkeys[1].ApplyTo(config.ClickThroughHotkey);
        AdditionalHotkeys[2].ApplyTo(config.TopRowHotkey);
        AdditionalHotkeys[3].ApplyTo(config.SettingsHotkey);
        AdditionalHotkeys[4].ApplyTo(config.IncreaseOpacityHotkey);
        AdditionalHotkeys[5].ApplyTo(config.DecreaseOpacityHotkey);
        config.ClickThrough = ClickThrough;
        config.AutoHideEnabled = AutoHideEnabled && !ClickThrough;
        config.AutoHideDelaySeconds = Math.Clamp(AutoHideDelaySeconds, 0.5, 30);
        config.WindowOpacity = Math.Clamp(WindowOpacityPercent / 100, 0.1, 1.0);
        config.KeyboardLayoutName = SelectedLayoutName;
        config.ShowAltLayout = ShowAltLayout;
        config.AltLayoutName = SelectedAltLayoutName;
        config.LearningModeEnabled = LearningModeEnabled;
        config.ReactiveShiftEnabled = ReactiveShiftEnabled;
        config.UseUserLayouts = UseUserLayouts;
        config.KanataEnabled = KanataEnabled;
        config.HideOnDefaultLayer = HideOnDefaultLayer;
        config.KeyboardFollowsMouse = KeyboardFollowsMouse;
        config.RememberWindowPosition = RememberWindowPosition;
        config.KeymapStyle = KeymapStyle;
        config.ShowTopRow = ShowTopRow;
        config.ShowGraveKey = ShowGraveKey;
        config.Use6ColumnLayout = Use6ColumnLayout;
        config.SplitWidth = Math.Clamp(SplitWidth, 30, 200);
        config.LastRowSplitWidth = Math.Clamp(LastRowSplitWidth, 30, 200);
        config.KeyboardScale = Math.Clamp(KeyboardScalePercent / 100, 0.5, 2.0);
        config.KeySize = Math.Clamp(KeySize, 30, 80);
        config.KeyPadding = Math.Clamp(KeyPadding, 0, 12);
        config.SpaceWidth = Math.Clamp(SpaceWidth, 120, 500);
        config.KeyBorderRadius = Math.Clamp(KeyBorderRadius, 0, 40);
        config.KeyBorderThickness = Math.Clamp(KeyBorderThickness, 0, 8);
        config.KeyShadowBlurRadius = Math.Clamp(KeyShadowBlurRadius, 0, 30);
        config.KeyShadowOffsetX = Math.Clamp(KeyShadowOffsetX, -20, 20);
        config.KeyShadowOffsetY = Math.Clamp(KeyShadowOffsetY, -20, 20);
        config.FontFamily = FontFamily;
        config.FontWeight = FontWeight;
        config.KeyFontSize = Math.Clamp(KeyFontSize, 12, 32);
        config.SpaceFontSize = Math.Clamp(SpaceFontSize, 12, 32);
        config.MarkersEnabled = MarkersEnabled;
        config.MarkerOffset = Math.Clamp(MarkerOffset, 0, 20);
        config.MarkerWidth = Math.Clamp(MarkerWidth, 0, 20);
        config.MarkerHeight = Math.Clamp(MarkerHeight, 0, 10);
        config.MarkerBorderRadius = Math.Clamp(MarkerBorderRadius, 0, 10);
        config.KeyPressedColor = KeyPressedColor;
        config.KeyNotPressedColor = CssColor.Normalize(KeyNotPressedColor, CssColor.DefaultKeyBackground);
        config.KeyTextColor = CssColor.Normalize(KeyTextColor, CssColor.DefaultKeyText);
        config.MarkerPressedColor = MarkerPressedColor;
        config.MarkerNotPressedColor = MarkerNotPressedColor;
        config.BorderPressedColor = BorderPressedColor;
        config.BorderNotPressedColor = BorderNotPressedColor;
        config.AnimationEnabled = AnimationEnabled;
        config.AnimationStyle = AnimationStyle;
        config.AnimationDuration = Math.Clamp(AnimationDuration, 50, 300);
        config.AnimationScale = Math.Clamp(AnimationScale, 1, 5);
        config.PinkyLeftColor = PinkyLeftColor;
        config.RingLeftColor = RingLeftColor;
        config.MiddleLeftColor = MiddleLeftColor;
        config.IndexLeftColor = IndexLeftColor;
        config.IndexRightColor = IndexRightColor;
        config.MiddleRightColor = MiddleRightColor;
        config.RingRightColor = RingRightColor;
        config.PinkyRightColor = PinkyRightColor;
        configService.Save(config);
        RequestClose?.Invoke(true);
    }

    // 使用应用内 RGBA 编辑器更新颜色，并按属性所用格式转换 CSS RGBA 或 WPF ARGB。
    private void PickColor(string? propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
            return;

        string currentColor = propertyName switch
        {
            nameof(KeyPressedColor) => KeyPressedColor,
            nameof(KeyNotPressedColor) => KeyNotPressedColor,
            nameof(KeyTextColor) => KeyTextColor,
            nameof(MarkerPressedColor) => MarkerPressedColor,
            nameof(MarkerNotPressedColor) => MarkerNotPressedColor,
            nameof(BorderPressedColor) => BorderPressedColor,
            nameof(BorderNotPressedColor) => BorderNotPressedColor,
            nameof(PinkyLeftColor) => PinkyLeftColor,
            nameof(RingLeftColor) => RingLeftColor,
            nameof(MiddleLeftColor) => MiddleLeftColor,
            nameof(IndexLeftColor) => IndexLeftColor,
            nameof(IndexRightColor) => IndexRightColor,
            nameof(MiddleRightColor) => MiddleRightColor,
            nameof(RingRightColor) => RingRightColor,
            nameof(PinkyRightColor) => PinkyRightColor,
            _ => "#FFFFFFFF"
        };

        bool cssColor = IsCssColorProperty(propertyName);
        string cssFallback = propertyName == nameof(KeyNotPressedColor)
            ? CssColor.DefaultKeyBackground
            : CssColor.DefaultKeyText;
        string initialCssColor = cssColor
            ? CssColor.Normalize(currentColor, cssFallback)
            : CssColor.FromWpf(currentColor, "#FFFFFFFF");
        var dialog = new ColorPickerWindow(initialCssColor)
        {
            Owner = System.Windows.Application.Current.Windows
                .OfType<System.Windows.Window>()
                .FirstOrDefault(window => window.IsActive)
        };
        dialog.SelectedColorChanged += color =>
            PreviewColor(propertyName, ConvertSelectedColor(color, cssColor, cssFallback));

        if (dialog.ShowDialog() != true)
        {
            PreviewColor(propertyName, currentColor);
            return;
        }

        SetColorProperty(propertyName, ConvertSelectedColor(dialog.SelectedCssColor, cssColor, cssFallback));
        PreviewChanged?.Invoke(this);
    }

    private static string ConvertSelectedColor(string color, bool cssColor, string cssFallback) =>
        cssColor
            ? CssColor.Normalize(color, cssFallback)
            : CssColor.ToWpf(color, "#FFFFFFFF");

    private void PreviewColor(string propertyName, string color)
    {
        suppressFullPreview = true;
        try
        {
            SetColorProperty(propertyName, color);
        }
        finally
        {
            suppressFullPreview = false;
        }

        ColorPreviewChanged?.Invoke(propertyName, color);
    }

    private void SetColorProperty(string propertyName, string color)
    {
        switch (propertyName)
        {
            case nameof(KeyPressedColor): KeyPressedColor = color; break;
            case nameof(KeyNotPressedColor): KeyNotPressedColor = color; break;
            case nameof(KeyTextColor): KeyTextColor = color; break;
            case nameof(MarkerPressedColor): MarkerPressedColor = color; break;
            case nameof(MarkerNotPressedColor): MarkerNotPressedColor = color; break;
            case nameof(BorderPressedColor): BorderPressedColor = color; break;
            case nameof(BorderNotPressedColor): BorderNotPressedColor = color; break;
            case nameof(PinkyLeftColor): PinkyLeftColor = color; break;
            case nameof(RingLeftColor): RingLeftColor = color; break;
            case nameof(MiddleLeftColor): MiddleLeftColor = color; break;
            case nameof(IndexLeftColor): IndexLeftColor = color; break;
            case nameof(IndexRightColor): IndexRightColor = color; break;
            case nameof(MiddleRightColor): MiddleRightColor = color; break;
            case nameof(RingRightColor): RingRightColor = color; break;
            case nameof(PinkyRightColor): PinkyRightColor = color; break;
        }
    }

    private static bool IsCssColorProperty(string propertyName) => propertyName is
        nameof(KeyNotPressedColor) or nameof(KeyTextColor);

    private void ResetLearningColors()
    {
        suppressFullPreview = true;
        try
        {
            PinkyLeftColor = "#FFED3345";
            RingLeftColor = "#FFFAA71D";
            MiddleLeftColor = "#FF70C27B";
            IndexLeftColor = "#FF00AFEB";
            IndexRightColor = "#FF5985BF";
            MiddleRightColor = "#FF97D6F5";
            RingRightColor = "#FFFFE8A0";
            PinkyRightColor = "#FFBDE0BF";
        }
        finally
        {
            suppressFullPreview = false;
        }

        PreviewChanged?.Invoke(this);
    }

    private static IReadOnlyList<KeyOption> CreateAvailableKeys()
    {
        var keys = new List<KeyOption>();
        for (char character = 'A'; character <= 'Z'; character++)
            keys.Add(new KeyOption(character.ToString(), Enum.Parse<Key>(character.ToString())));
        for (int number = 0; number <= 9; number++)
            keys.Add(new KeyOption(number.ToString(), (Key)((int)Key.D0 + number)));
        for (int number = 1; number <= 12; number++)
            keys.Add(new KeyOption($"F{number}", (Key)((int)Key.F1 + number - 1)));

        keys.AddRange(
        [
            new KeyOption("Insert", Key.Insert),
            new KeyOption("Delete", Key.Delete),
            new KeyOption("Home", Key.Home),
            new KeyOption("End", Key.End),
            new KeyOption("Escape", Key.Escape),
            new KeyOption("Space", Key.Space),
            new KeyOption("Tab", Key.Tab)
            ,new KeyOption("Up", Key.Up)
            ,new KeyOption("Down", Key.Down)
            ,new KeyOption("Left", Key.Left)
            ,new KeyOption("Right", Key.Right)
        ]);
        return keys;
    }

    private static string GetHotkeySignature(bool ctrl, bool shift, bool alt, bool win, Key key) =>
        $"{ctrl}:{shift}:{alt}:{win}:{key}";
}

public sealed class HotkeyBindingViewModel : ObservableObject
{
    private bool enabled;
    private bool ctrl;
    private bool shift;
    private bool alt;
    private bool win;
    private KeyOption? selectedKey;

    public HotkeyBindingViewModel(string name, HotkeyConfig config, IReadOnlyList<KeyOption> keys)
    {
        Name = name;
        enabled = config.Enabled;
        ctrl = config.Ctrl;
        shift = config.Shift;
        alt = config.Alt;
        win = config.Win;
        selectedKey = keys.FirstOrDefault(option => option.Key == config.Key) ?? keys[0];
        AvailableKeys = keys;
    }

    public string Name { get; }
    public IReadOnlyList<KeyOption> AvailableKeys { get; }
    public bool Enabled { get => enabled; set => SetProperty(ref enabled, value); }
    public bool Ctrl { get => ctrl; set => SetProperty(ref ctrl, value); }
    public bool Shift { get => shift; set => SetProperty(ref shift, value); }
    public bool Alt { get => alt; set => SetProperty(ref alt, value); }
    public bool Win { get => win; set => SetProperty(ref win, value); }
    public KeyOption? SelectedKey { get => selectedKey; set => SetProperty(ref selectedKey, value); }

    public void ApplyTo(HotkeyConfig config)
    {
        config.Enabled = Enabled;
        config.Ctrl = Ctrl;
        config.Shift = Shift;
        config.Alt = Alt;
        config.Win = Win;
        if (SelectedKey is not null)
            config.Key = SelectedKey.Key;
    }

    public string GetSignature() =>
        $"{Ctrl}:{Shift}:{Alt}:{Win}:{SelectedKey?.Key ?? Key.None}";
}
