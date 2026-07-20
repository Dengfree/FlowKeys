using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Text.Json;
using FlowKeys.Models;
using FlowKeys.Services;
using FlowKeys.ViewModels;
using Forms = System.Windows.Forms;
using NativeMethods = FlowKeys.Infrastructure.WinApi;

namespace FlowKeys;

/// <summary>
/// 悬浮键盘主窗口，负责协调配置、输入、全局热键、托盘、窗口状态和布局切换。
/// </summary>
public partial class MainWindow : Window
{
    private const int HotkeyId = 9000;
    private const int AutoHideHotkeyId = 9001;
    private const int ClickThroughHotkeyId = 9002;
    private const int TopRowHotkeyId = 9003;
    private const int SettingsHotkeyId = 9004;
    private const int IncreaseOpacityHotkeyId = 9005;
    private const int DecreaseOpacityHotkeyId = 9006;
    private static readonly Duration FadeDuration = new(TimeSpan.FromMilliseconds(200));

    private readonly IConfigService configService;
    private readonly IKeyboardInputService keyboardInputService;
    private readonly IKeyboardHookService keyboardHookService;
    private readonly IGlobalHotkeyService globalHotkeyService;
    private readonly FlowKeysConfigService flowKeysConfigService;
    private readonly KanataService kanataService;
    private readonly MainWindowViewModel viewModel;
    private readonly AppConfig config;
    private FlowKeysConfig flowKeysConfig;
    private readonly DispatcherTimer autoHideTimer;
    private readonly DispatcherTimer statusTimer;
    private readonly DispatcherTimer mouseFollowTimer;
    private readonly DispatcherTimer positionSaveTimer;

    private Forms.NotifyIcon? notifyIcon;
    private System.Drawing.Icon? trayIcon;
    private Forms.ToolStripMenuItem? clickThroughMenuItem;
    private Forms.ToolStripMenuItem? autoHideMenuItem;
    private Forms.ToolStripMenuItem? kanataStatusMenuItem;
    private HwndSource? windowSource;
    private IntPtr windowHandle;
    private bool isVisible;
    private bool isCleanedUp;
    private bool isHotkeyRegistered;
    private bool isClickThrough;
    private bool hiddenByDefaultLayerPolicy;
    private SettingsWindow? activeSettingsWindow;
    private int visibilityVersion;
    private readonly LayerStateTracker layerState = new();
    private bool isPositioningWindow;
    private string? lastMouseMonitor;

    public MainWindow()
    {
        InitializeComponent();

        // 先加载普通配置和高级布局配置，再创建依赖这些配置的服务与视图模型。
        configService = new ConfigService();
        config = configService.Load();
        flowKeysConfigService = new FlowKeysConfigService();
        flowKeysConfig = flowKeysConfigService.Load();
        if (config.UseUserLayouts && !string.IsNullOrWhiteSpace(flowKeysConfig.DefaultUserLayout))
            config.KeyboardLayoutName = flowKeysConfig.DefaultUserLayout;
        if (config.ShowAltLayout && !string.IsNullOrWhiteSpace(flowKeysConfig.AltLayout))
            config.AltLayoutName = flowKeysConfig.AltLayout;
        kanataService = new KanataService();
        kanataService.LayerChanged += OnKanataLayerChanged;
        kanataService.ConnectionStateChanged += OnKanataConnectionStateChanged;
        kanataService.Disconnected += OnKanataDisconnected;
        NormalizeExclusiveModes();
        keyboardInputService = new KeyboardInputService();
        keyboardHookService = new KeyboardHookService();
        globalHotkeyService = new GlobalHotkeyService();
        viewModel = new MainWindowViewModel(config, keyboardInputService);
        viewModel.ApplyPreferences(config, flowKeysConfig);
        autoHideTimer = new DispatcherTimer();
        autoHideTimer.Tick += (_, _) =>
        {
            autoHideTimer.Stop();
            if (config.AutoHideEnabled && isVisible)
                HideKeyboard();
        };
        statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        statusTimer.Tick += (_, _) =>
        {
            statusTimer.Stop();
            StatusOverlay.Visibility = Visibility.Collapsed;
        };
        mouseFollowTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        mouseFollowTimer.Tick += (_, _) => FollowMouseMonitor();
        positionSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        positionSaveTimer.Tick += (_, _) =>
        {
            positionSaveTimer.Stop();
            SaveWindowPosition();
        };

        viewModel.RequestMinimize += (_, _) => HideKeyboard();
        viewModel.RequestExit += (_, _) => System.Windows.Application.Current.Shutdown();
        keyboardHookService.KeyStateChanged += OnPhysicalKeyStateChanged;
        keyboardHookService.CapsLockChanged += OnPhysicalCapsLockChanged;
        keyboardHookService.EscapeReleased += OnEscapeReleased;
        LocationChanged += (_, _) => ScheduleWindowPositionSave();
        DataContext = viewModel;
        AppLogger.Info(nameof(MainWindow), "主窗口已创建");
    }

    // 使用显示器物理像素定位窗口，避免 WPF 逻辑坐标在不同 DPI 显示器间产生偏移。
    private void PositionWindow(bool resetToDefault = false)
    {
        Forms.Screen screen = ResolveTargetScreen(resetToDefault);
        System.Drawing.Rectangle workArea = screen.WorkingArea;
        double windowWidth = ActualWidth > 0 ? ActualWidth : Width;
        double windowHeight = ActualHeight > 0 ? ActualHeight : Height;
        (double scaleX, double scaleY) = GetMonitorScale(screen);
        double physicalWidth = windowWidth * scaleX;
        double physicalHeight = windowHeight * scaleY;
        double physicalLeft;
        double physicalTop;

        if (!resetToDefault && !config.KeyboardFollowsMouse && config.RememberWindowPosition &&
            config.HasSavedWindowPosition && screen.DeviceName.Equals(config.WindowMonitor, StringComparison.OrdinalIgnoreCase))
        {
            physicalLeft = workArea.Left + config.WindowOffsetX;
            physicalTop = workArea.Top + config.WindowOffsetY;
        }
        else
        {
            physicalLeft = workArea.Left + (workArea.Width - physicalWidth) / 2;
            physicalTop = workArea.Bottom - physicalHeight - 12 * scaleY;
        }

        physicalLeft = Math.Clamp(physicalLeft, workArea.Left, Math.Max(workArea.Left, workArea.Right - physicalWidth));
        physicalTop = Math.Clamp(physicalTop, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - physicalHeight));
        isPositioningWindow = true;
        try
        {
            IntPtr handle = windowHandle != IntPtr.Zero
                ? windowHandle
                : new WindowInteropHelper(this).Handle;
            NativeMethods.SetWindowPos(
                handle,
                IntPtr.Zero,
                (int)Math.Round(physicalLeft),
                (int)Math.Round(physicalTop),
                0,
                0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
        }
        finally
        {
            isPositioningWindow = false;
        }
    }

    private Forms.Screen ResolveTargetScreen(bool resetToDefault)
    {
        if (config.KeyboardFollowsMouse)
            return Forms.Screen.FromPoint(Forms.Cursor.Position);
        if (!resetToDefault && config.RememberWindowPosition && !string.IsNullOrWhiteSpace(config.WindowMonitor))
            return Forms.Screen.AllScreens.FirstOrDefault(screen =>
                screen.DeviceName.Equals(config.WindowMonitor, StringComparison.OrdinalIgnoreCase))
                ?? Forms.Screen.PrimaryScreen!;
        return Forms.Screen.PrimaryScreen!;
    }

    private static (double X, double Y) GetMonitorScale(Forms.Screen screen)
    {
        try
        {
            var point = new NativeMethods.POINT { X = screen.Bounds.Left + 1, Y = screen.Bounds.Top + 1 };
            IntPtr monitor = NativeMethods.MonitorFromPoint(point, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero && NativeMethods.GetDpiForMonitor(monitor, 0, out uint dpiX, out uint dpiY) == 0)
                return (dpiX / 96d, dpiY / 96d);
        }
        catch (DllNotFoundException)
        {
        }

        return (1, 1);
    }

    private void ScheduleWindowPositionSave()
    {
        if (isPositioningWindow || config.KeyboardFollowsMouse || !config.RememberWindowPosition || !IsLoaded)
            return;
        positionSaveTimer.Stop();
        positionSaveTimer.Start();
    }

    // 保存相对于当前显示器工作区的偏移，而不是保存桌面的绝对坐标。
    private void SaveWindowPosition()
    {
        if (isPositioningWindow || config.KeyboardFollowsMouse || !config.RememberWindowPosition || !IsLoaded)
            return;

        System.Windows.Point physicalPoint = PointToScreen(new System.Windows.Point(0, 0));
        var point = new System.Drawing.Point((int)Math.Round(physicalPoint.X), (int)Math.Round(physicalPoint.Y));
        Forms.Screen screen = Forms.Screen.FromPoint(point);
        config.WindowMonitor = screen.DeviceName;
        config.WindowOffsetX = physicalPoint.X - screen.WorkingArea.Left;
        config.WindowOffsetY = physicalPoint.Y - screen.WorkingArea.Top;
        config.HasSavedWindowPosition = true;
        configService.Save(config);
    }

    // 鼠标跨越显示器时，把键盘移动到鼠标所在显示器的默认位置。
    private void FollowMouseMonitor()
    {
        Forms.Screen screen = Forms.Screen.FromPoint(Forms.Cursor.Position);
        if (screen.DeviceName.Equals(lastMouseMonitor, StringComparison.OrdinalIgnoreCase))
            return;
        lastMouseMonitor = screen.DeviceName;
        PositionWindow();
    }

    // 窗口句柄创建后才能设置 Win32 扩展样式、消息钩子和全局快捷键。
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        PositionWindow();
        windowHandle = new WindowInteropHelper(this).Handle;
        keyboardInputService.SetKeyboardWindowHandle(windowHandle);

        int extendedStyle = NativeMethods.GetWindowLong(windowHandle, NativeMethods.GWL_EXSTYLE);
        NativeMethods.SetWindowLong(
            windowHandle,
            NativeMethods.GWL_EXSTYLE,
            extendedStyle | NativeMethods.WS_EX_NOACTIVATE);
        SetClickThrough(config.ClickThrough, save: false);

        windowSource = HwndSource.FromHwnd(windowHandle);
        windowSource.AddHook(WndProc);

        RegisterHotkeys();
        InitializeTrayIcon();

        PhysicalKeyboardState state = keyboardHookService.ReadCurrentState();
        viewModel.InitializePhysicalState(
            state.CapsLock,
            state.ShiftPressed,
            state.CtrlPressed,
            state.AltPressed,
            state.WinPressed);
        keyboardHookService.Start();

        isVisible = true;
        Topmost = true;
        ApplySettings();
        if (config.HideAtStartup)
            Dispatcher.BeginInvoke(HideKeyboard, DispatcherPriority.Loaded);
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        Cleanup();
    }

    /// <summary>释放全局钩子、热键、计时器、Kanata 连接和托盘图标。</summary>
    public void Cleanup()
    {
        if (isCleanedUp)
            return;

        isCleanedUp = true;
        autoHideTimer.Stop();
        statusTimer.Stop();
        mouseFollowTimer.Stop();
        positionSaveTimer.Stop();
        viewModel.ReleaseActiveModifiers();
        keyboardHookService.Dispose();
        globalHotkeyService.Dispose();
        kanataService.Dispose();

        if (windowSource is not null)
        {
            windowSource.RemoveHook(WndProc);
            windowSource = null;
        }

        if (notifyIcon is not null)
        {
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            notifyIcon = null;
        }
        trayIcon?.Dispose();
        trayIcon = null;
    }

    // 构建托盘右键菜单；所有菜单回调都切回 WPF UI 线程执行。
    private void InitializeTrayIcon()
    {
        trayIcon = LoadTrayIcon();
        notifyIcon = new Forms.NotifyIcon
        {
            Icon = trayIcon,
            Text = $"FlowKeys ({config.Hotkey.GetDisplayString()})",
            Visible = true,
            BalloonTipTitle = isHotkeyRegistered ? "FlowKeys 已启动" : "FlowKeys 已启动（热键未注册）",
            BalloonTipText = isHotkeyRegistered
                ? $"按 {config.Hotkey.GetDisplayString()} 显示/隐藏键盘\n双击托盘图标也可显示/隐藏"
                : "双击托盘图标显示/隐藏键盘\n或右键选择\"显示/隐藏\""
        };
        notifyIcon.ShowBalloonTip(3000);
        notifyIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ToggleVisibility);

        var contextMenu = new Forms.ContextMenuStrip();
        contextMenu.Items.Add($"显示/隐藏\t{GetHotkeyLabel(config.Hotkey)}", null, (_, _) => Dispatcher.Invoke(ToggleVisibility));
        clickThroughMenuItem = new Forms.ToolStripMenuItem($"观察模式（鼠标穿透）\t{GetHotkeyLabel(config.ClickThroughHotkey)}")
        {
            Checked = isClickThrough,
            CheckOnClick = false
        };
        clickThroughMenuItem.Click += (_, _) => Dispatcher.Invoke(ToggleClickThrough);
        contextMenu.Items.Add(clickThroughMenuItem);

        autoHideMenuItem = new Forms.ToolStripMenuItem($"自动隐藏\t{GetHotkeyLabel(config.AutoHideHotkey)}")
        {
            Checked = config.AutoHideEnabled,
            CheckOnClick = false
        };
        autoHideMenuItem.Click += (_, _) => Dispatcher.Invoke(ToggleAutoHide);
        contextMenu.Items.Add(autoHideMenuItem);
        contextMenu.Items.Add($"显示/隐藏顶部数字行\t{GetHotkeyLabel(config.TopRowHotkey)}", null, (_, _) => Dispatcher.Invoke(ToggleTopRow));

        var opacityMenu = new Forms.ToolStripMenuItem("透明度");
        foreach (int opacityPercent in new[] { 0, 25, 50, 75, 100 })
        {
            double opacity = opacityPercent / 100d;
            var opacityItem = new Forms.ToolStripMenuItem($"{opacityPercent}%")
            {
                Checked = Math.Abs(config.WindowOpacity - opacity) < 0.001,
                CheckOnClick = false,
                Tag = opacity
            };
            opacityItem.Click += (_, _) => Dispatcher.Invoke(() =>
            {
                SetOpacity(opacity);
                foreach (Forms.ToolStripMenuItem item in opacityMenu.DropDownItems.OfType<Forms.ToolStripMenuItem>())
                    item.Checked = item.Tag is double value && Math.Abs(value - opacity) < 0.001;
            });
            opacityMenu.DropDownItems.Add(opacityItem);
        }
        contextMenu.Items.Add(opacityMenu);
        contextMenu.Items.Add("重置位置", null, (_, _) => Dispatcher.Invoke(() =>
        {
            config.HasSavedWindowPosition = false;
            config.WindowMonitor = null;
            configService.Save(config);
            PositionWindow(resetToDefault: true);
            ShowStatusMessage("位置已重置");
        }));
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add($"设置...\t{GetHotkeyLabel(config.SettingsHotkey)}", null, (_, _) => Dispatcher.Invoke(OpenSettings));
        contextMenu.Items.Add("打开高级配置", null, (_, _) => Dispatcher.Invoke(flowKeysConfigService.Open));
        contextMenu.Items.Add("重载高级配置", null, (_, _) => Dispatcher.Invoke(() => ReloadFlowKeysConfig(true)));
        kanataStatusMenuItem = new Forms.ToolStripMenuItem("Kanata：未启用") { Enabled = false };
        contextMenu.Items.Add(kanataStatusMenuItem);
        contextMenu.Items.Add(new Forms.ToolStripSeparator());
        contextMenu.Items.Add("退出", null, (_, _) => Dispatcher.Invoke(System.Windows.Application.Current.Shutdown));
        notifyIcon.ContextMenuStrip = contextMenu;
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/FlowKeys;component/FlowF_IconPack/FlowF.ico"));
        if (resource is null)
            return (System.Drawing.Icon)System.Drawing.SystemIcons.Application.Clone();

        using (resource.Stream)
        using (var icon = new System.Drawing.Icon(resource.Stream, Forms.SystemInformation.SmallIconSize))
            return (System.Drawing.Icon)icon.Clone();
    }

    // 设置窗口使用实时预览；取消时会恢复打开窗口前复制的配置。
    private void OpenSettings()
    {
        if (activeSettingsWindow is not null)
        {
            activeSettingsWindow.Activate();
            return;
        }

        AppConfig originalConfig = JsonSerializer.Deserialize<AppConfig>(JsonSerializer.Serialize(config))!;

        activeSettingsWindow = new SettingsWindow(
            config,
            configService,
            flowKeysConfigService,
            PreviewSettings,
            PreviewColorSettings,
            () => ReloadFlowKeysConfig(true));
        bool? result = activeSettingsWindow.ShowDialog();
        activeSettingsWindow = null;
        if (result != true)
        {
            CopyConfig(originalConfig, config);
            ApplySettings();
            return;
        }

        RegisterHotkeys();
        viewModel.RefreshInfoText();
        ApplySettings();
        RefreshTrayIcon();

        if (notifyIcon is null)
            return;

        notifyIcon.Text = $"FlowKeys ({config.Hotkey.GetDisplayString()})";
        notifyIcon.BalloonTipTitle = "快捷键已更新";
        notifyIcon.BalloonTipText = $"新快捷键: {config.Hotkey.GetDisplayString()}";
        notifyIcon.ShowBalloonTip(2000);
    }

    private void RefreshTrayIcon()
    {
        if (notifyIcon is not null)
        {
            notifyIcon.Visible = false;
            notifyIcon.ContextMenuStrip?.Dispose();
            notifyIcon.Dispose();
            notifyIcon = null;
        }
        trayIcon?.Dispose();
        trayIcon = null;
        InitializeTrayIcon();
    }

    // 把设置页当前值临时应用到主窗口，但不在此处提交设置窗口的保存结果。
    private void PreviewSettings(SettingsWindowViewModel settings)
    {
        config.ClickThrough = settings.ClickThrough;
        config.AutoHideEnabled = settings.AutoHideEnabled && !settings.ClickThrough;
        config.AutoHideDelaySeconds = Math.Clamp(settings.AutoHideDelaySeconds, 0.5, 30);
        config.WindowOpacity = Math.Clamp(settings.WindowOpacityPercent / 100, 0.1, 1.0);
        config.KeyboardLayoutName = settings.SelectedLayoutName;
        config.ShowAltLayout = settings.ShowAltLayout;
        config.AltLayoutName = settings.SelectedAltLayoutName;
        config.LearningModeEnabled = settings.LearningModeEnabled;
        config.ReactiveShiftEnabled = settings.ReactiveShiftEnabled;
        config.UseUserLayouts = settings.UseUserLayouts;
        config.KanataEnabled = settings.KanataEnabled;
        config.HideOnDefaultLayer = settings.HideOnDefaultLayer;
        config.KeyboardFollowsMouse = settings.KeyboardFollowsMouse;
        config.RememberWindowPosition = settings.RememberWindowPosition;
        config.KeymapStyle = settings.KeymapStyle;
        config.ShowTopRow = settings.ShowTopRow;
        config.ShowGraveKey = settings.ShowGraveKey;
        config.Use6ColumnLayout = settings.Use6ColumnLayout;
        config.SplitWidth = settings.SplitWidth;
        config.LastRowSplitWidth = settings.LastRowSplitWidth;
        config.KeyboardScale = Math.Clamp(settings.KeyboardScalePercent / 100, 0.5, 2.0);
        config.KeySize = settings.KeySize;
        config.KeyPadding = settings.KeyPadding;
        config.SpaceWidth = settings.SpaceWidth;
        config.KeyBorderRadius = settings.KeyBorderRadius;
        config.KeyBorderThickness = settings.KeyBorderThickness;
        config.KeyShadowBlurRadius = settings.KeyShadowBlurRadius;
        config.KeyShadowOffsetX = settings.KeyShadowOffsetX;
        config.KeyShadowOffsetY = settings.KeyShadowOffsetY;
        config.FontFamily = settings.FontFamily;
        config.FontWeight = settings.FontWeight;
        config.KeyFontSize = settings.KeyFontSize;
        config.SpaceFontSize = settings.SpaceFontSize;
        config.MarkersEnabled = settings.MarkersEnabled;
        config.MarkerOffset = settings.MarkerOffset;
        config.MarkerWidth = settings.MarkerWidth;
        config.MarkerHeight = settings.MarkerHeight;
        config.MarkerBorderRadius = settings.MarkerBorderRadius;
        config.KeyPressedColor = settings.KeyPressedColor;
        config.KeyNotPressedColor = settings.KeyNotPressedColor;
        config.KeyTextColor = settings.KeyTextColor;
        config.MarkerPressedColor = settings.MarkerPressedColor;
        config.MarkerNotPressedColor = settings.MarkerNotPressedColor;
        config.BorderPressedColor = settings.BorderPressedColor;
        config.BorderNotPressedColor = settings.BorderNotPressedColor;
        config.AnimationEnabled = settings.AnimationEnabled;
        config.AnimationStyle = settings.AnimationStyle;
        config.AnimationDuration = settings.AnimationDuration;
        config.AnimationScale = settings.AnimationScale;
        config.PinkyLeftColor = settings.PinkyLeftColor;
        config.RingLeftColor = settings.RingLeftColor;
        config.MiddleLeftColor = settings.MiddleLeftColor;
        config.IndexLeftColor = settings.IndexLeftColor;
        config.IndexRightColor = settings.IndexRightColor;
        config.MiddleRightColor = settings.MiddleRightColor;
        config.RingRightColor = settings.RingRightColor;
        config.PinkyRightColor = settings.PinkyRightColor;
        ApplySettings();
    }

    private void PreviewColorSettings(string propertyName, string color) =>
        viewModel.ApplyColorPreview(propertyName, color);

    private static void CopyConfig(AppConfig source, AppConfig destination)
    {
        foreach (System.Reflection.PropertyInfo property in typeof(AppConfig).GetProperties())
        {
            if (property.CanRead && property.CanWrite)
                property.SetValue(destination, property.GetValue(source));
        }
    }

    // 注册全部已启用的系统级快捷键，并记录被其他程序占用的组合。
    private void RegisterHotkeys()
    {
        globalHotkeyService.UnregisterAll();
        if (!config.HotkeysEnabled)
        {
            isHotkeyRegistered = false;
            return;
        }

        isHotkeyRegistered = RegisterConfiguredHotkey(HotkeyId, config.Hotkey);
        RegisterConfiguredHotkey(AutoHideHotkeyId, config.AutoHideHotkey);
        RegisterConfiguredHotkey(ClickThroughHotkeyId, config.ClickThroughHotkey);
        RegisterConfiguredHotkey(TopRowHotkeyId, config.TopRowHotkey);
        RegisterConfiguredHotkey(SettingsHotkeyId, config.SettingsHotkey);
        RegisterConfiguredHotkey(IncreaseOpacityHotkeyId, config.IncreaseOpacityHotkey);
        RegisterConfiguredHotkey(DecreaseOpacityHotkeyId, config.DecreaseOpacityHotkey);
        if (isHotkeyRegistered)
            return;

        MessageBoxResult result = System.Windows.MessageBox.Show(
            "注册全局热键失败，可能已被其他程序占用。\n\n" +
            "您仍然可以：\n" +
            "• 双击系统托盘图标显示/隐藏键盘\n" +
            "• 右键托盘图标选择\"显示/隐藏\"\n\n" +
            "是否打开设置更改热键？",
            "热键注册失败",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
            OpenSettings();
    }

    private bool RegisterConfiguredHotkey(int hotkeyId, HotkeyConfig hotkey) =>
        !hotkey.Enabled || RegisterHotkeyWithLogging(hotkeyId, hotkey);

    private bool RegisterHotkeyWithLogging(int hotkeyId, HotkeyConfig hotkey)
    {
        bool registered = globalHotkeyService.Register(windowHandle, hotkeyId, hotkey);
        if (!registered)
            AppLogger.Warning(nameof(MainWindow), $"快捷键注册失败：{hotkey.GetDisplayString()}");
        return registered;
    }

    private string GetHotkeyLabel(HotkeyConfig hotkey) =>
        config.HotkeysEnabled && hotkey.Enabled ? hotkey.GetDisplayString() : string.Empty;

    // 接收 WM_HOTKEY，并按照注册时分配的 ID 分发到对应功能。
    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == NativeMethods.WM_MOUSEACTIVATE)
        {
            handled = true;
            return new IntPtr(NativeMethods.MA_NOACTIVATE);
        }

        if (message == NativeMethods.WM_HOTKEY)
        {
            switch (wParam.ToInt32())
            {
                case HotkeyId: ToggleVisibility(); break;
                case AutoHideHotkeyId: ToggleAutoHide(); break;
                case ClickThroughHotkeyId: ToggleClickThrough(); break;
                case TopRowHotkeyId: ToggleTopRow(); break;
                case SettingsHotkeyId: OpenSettings(); break;
                case IncreaseOpacityHotkeyId: AdjustOpacity(0.05); break;
                case DecreaseOpacityHotkeyId: AdjustOpacity(-0.05); break;
                default: return IntPtr.Zero;
            }
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ToggleVisibility()
    {
        if (isVisible)
            HideKeyboard();
        else
            ShowKeyboard();
    }

    // 开启鼠标穿透时强制关闭自动隐藏；关闭穿透后用户可再次开启自动隐藏。
    private void ToggleClickThrough()
    {
        bool enable = !isClickThrough;
        if (enable)
        {
            config.AutoHideEnabled = false;
            autoHideTimer.Stop();
        }

        SetClickThrough(enable);
        UpdateModeMenuItems();
        ShowStatusMessage(isClickThrough ? "观察模式已开启" : "交互模式已开启", isClickThrough ? "◎" : "◉");
    }

    // 开启自动隐藏时退出鼠标穿透，保证两种模式始终互斥。
    private void ToggleAutoHide()
    {
        bool enable = !config.AutoHideEnabled;
        if (enable)
            SetClickThrough(false, save: false);

        config.AutoHideEnabled = enable;
        configService.Save(config);
        UpdateModeMenuItems();

        if (config.AutoHideEnabled)
            ResetAutoHideTimer();
        else
            autoHideTimer.Stop();

        ShowStatusMessage(config.AutoHideEnabled ? "自动隐藏已开启" : "自动隐藏已关闭", "◷");
    }

    private void ToggleTopRow()
    {
        config.ShowTopRow = !config.ShowTopRow;
        configService.Save(config);
        viewModel.ApplyPreferences(config, flowKeysConfig);
        Dispatcher.BeginInvoke(() => PositionWindow(), DispatcherPriority.Loaded);
        ShowStatusMessage(config.ShowTopRow ? "顶部数字行已显示" : "顶部数字行已隐藏", "⌨");
    }

    // 透明度快捷键按固定步长调整，预设菜单则通过 SetOpacity 设置绝对值。
    private void AdjustOpacity(double amount)
    {
        config.WindowOpacity = Math.Clamp(config.WindowOpacity + amount, 0.1, 1.0);
        ApplyOpacityChange();
    }

    private void SetOpacity(double opacity)
    {
        config.WindowOpacity = Math.Clamp(opacity, 0, 1.0);
        ApplyOpacityChange();
    }

    private void ApplyOpacityChange()
    {
        configService.Save(config);
        if (!isVisible)
            ShowKeyboard();
        else
            FadeTo(config.WindowOpacity);
        ShowStatus($"透明度：{config.WindowOpacity:P0}", "◐");
        ResetAutoHideTimer();
    }

    private void ShowStatusMessage(string message, string icon = "●")
    {
        if (!isVisible)
            ShowKeyboard();
        ShowStatus(message, icon);
        ResetAutoHideTimer();
    }

    // 显示时先把透明度归零，再淡入到用户配置值，并重新启动自动隐藏计时。
    private void ShowKeyboard()
    {
        if (ShouldHideOnDefaultLayer())
            return;

        hiddenByDefaultLayerPolicy = false;
        visibilityVersion++;
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Show();
        Topmost = true;
        isVisible = true;
        FadeTo(config.WindowOpacity);
        ResetAutoHideTimer();
    }

    // 淡出结束后才真正隐藏窗口；版本号用于忽略过期动画的回调。
    private void HideKeyboard(bool dueToDefaultLayerPolicy = false)
    {
        if (!isVisible)
            return;

        hiddenByDefaultLayerPolicy = dueToDefaultLayerPolicy;
        int version = ++visibilityVersion;
        autoHideTimer.Stop();
        viewModel.ReleaseActiveModifiers();
        isVisible = false;
        FadeTo(0, () =>
        {
            if (version == visibilityVersion && !isVisible)
                Hide();
        });
    }

    // 统一执行窗口透明度动画，0 表示淡出，其他值限制在可见范围内。
    private void FadeTo(double targetOpacity, Action? completed = null)
    {
        var animation = new DoubleAnimation
        {
            To = Math.Clamp(targetOpacity, 0.1, 1.0),
            Duration = FadeDuration,
            FillBehavior = FillBehavior.Stop
        };
        if (targetOpacity <= 0)
            animation.To = 0;
        animation.Completed += (_, _) =>
        {
            Opacity = targetOpacity;
            completed?.Invoke();
        };
        BeginAnimation(OpacityProperty, animation);
    }

    // 通过 WS_EX_TRANSPARENT 控制鼠标事件是否直接传递给下方窗口。
    private void SetClickThrough(bool enabled, bool save = true)
    {
        isClickThrough = enabled;
        config.ClickThrough = enabled;

        if (windowHandle != IntPtr.Zero)
        {
            int style = NativeMethods.GetWindowLong(windowHandle, NativeMethods.GWL_EXSTYLE);
            style = enabled
                ? style | NativeMethods.WS_EX_TRANSPARENT
                : style & ~NativeMethods.WS_EX_TRANSPARENT;
            NativeMethods.SetWindowLong(windowHandle, NativeMethods.GWL_EXSTYLE, style);
        }

        if (save)
            configService.Save(config);
    }

    // 兼容旧配置：若两种互斥模式同时为 true，优先保留鼠标穿透。
    private void NormalizeExclusiveModes()
    {
        if (!config.ClickThrough || !config.AutoHideEnabled)
            return;

        config.AutoHideEnabled = false;
        configService.Save(config);
    }

    // 将当前配置一次性同步到窗口样式、布局、计时器和 Kanata 服务。
    private void ApplySettings()
    {
        NormalizeExclusiveModes();
        SetClickThrough(config.ClickThrough, save: false);
        UpdateModeMenuItems();
        FadeTo(config.WindowOpacity);
        viewModel.ApplyPreferences(config, flowKeysConfig);
        Dispatcher.BeginInvoke(() => PositionWindow(), DispatcherPriority.Loaded);
        if (config.KeyboardFollowsMouse)
        {
            lastMouseMonitor = null;
            mouseFollowTimer.Start();
        }
        else
        {
            mouseFollowTimer.Stop();
        }
        if (config.KanataEnabled)
            kanataService.Start(flowKeysConfig.KanataHost, flowKeysConfig.KanataPort);
        else
        {
            kanataService.Stop();
            if (kanataStatusMenuItem is not null)
                kanataStatusMenuItem.Text = "Kanata：未启用";
        }

        ApplyLayerVisibilityPolicy();

        if (config.AutoHideEnabled)
            ResetAutoHideTimer();
        else
            autoHideTimer.Stop();
    }

    private void UpdateModeMenuItems()
    {
        if (clickThroughMenuItem is not null)
            clickThroughMenuItem.Checked = isClickThrough;
        if (autoHideMenuItem is not null)
            autoHideMenuItem.Checked = config.AutoHideEnabled;
    }

    // 重载高级配置后清空旧层状态，防止已不存在的层继续生效。
    private void ReloadFlowKeysConfig(bool showStatus)
    {
        flowKeysConfig = flowKeysConfigService.Load();
        AppLogger.Info(nameof(MainWindow), "FlowKeys 高级配置已重载");
        layerState.Reset();
        if (config.UseUserLayouts && !string.IsNullOrWhiteSpace(flowKeysConfig.DefaultUserLayout))
            config.KeyboardLayoutName = flowKeysConfig.DefaultUserLayout;
        if (config.ShowAltLayout && !string.IsNullOrWhiteSpace(flowKeysConfig.AltLayout))
            config.AltLayoutName = flowKeysConfig.AltLayout;

        viewModel.ApplyPreferences(config, flowKeysConfig);
        if (config.KanataEnabled)
            kanataService.Start(flowKeysConfig.KanataHost, flowKeysConfig.KanataPort);
        if (showStatus)
            ShowStatusMessage("高级配置已重载");
    }

    // 每次发生用户交互时重新计算自动隐藏倒计时。
    private void ResetAutoHideTimer()
    {
        autoHideTimer.Stop();
        if (!config.AutoHideEnabled || !isVisible || !IsDefaultLayer())
            return;

        autoHideTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(config.AutoHideDelaySeconds, 0.5, 30));
        autoHideTimer.Start();
    }

    private void ShowStatus(string message, string icon = "●")
    {
        StatusIcon.Text = icon;
        StatusText.Text = message;
        StatusOverlay.Visibility = Visibility.Visible;
        statusTimer.Stop();
        statusTimer.Start();
    }

    // 全局键盘钩子的回调可能不在 UI 线程，因此统一调度到 Dispatcher。
    private void OnPhysicalKeyStateChanged(int virtualKey, bool isKeyDown)
    {
        Dispatcher.InvokeAsync(() =>
        {
            string keyName = MainWindowViewModel.GetCanonicalKeyName(virtualKey);
            HandleUserLayerTrigger(keyName, isKeyDown);
            viewModel.SetPhysicalKeyState(virtualKey, isKeyDown);
            if (!isKeyDown)
                return;

            if (flowKeysConfig.IgnoredKeys.Any(ignored =>
                MainWindowViewModel.NormalizeKeyName(ignored).Equals(keyName, StringComparison.OrdinalIgnoreCase)))
                return;

            if (!isVisible && !ShouldHideOnDefaultLayer())
                ShowKeyboard();
            else
                ResetAutoHideTimer();
        });
    }

    // 根据高级配置中的 held/toggle 触发键更新用户层状态。
    private void HandleUserLayerTrigger(string keyName, bool isKeyDown)
    {
        if (!config.UseUserLayouts || config.KanataEnabled)
            return;

        KeyboardLayout? layer = flowKeysConfig.UserLayouts.FirstOrDefault(candidate =>
            candidate.Trigger is not null &&
            MainWindowViewModel.NormalizeKeyName(candidate.Trigger).Equals(keyName, StringComparison.OrdinalIgnoreCase));
        if (layer is null)
            return;

        if (layerState.Process(layer, keyName, isKeyDown))
            ApplyActiveUserLayer();
    }

    // Held 层优先于 Toggle 层；没有活动层时恢复默认用户布局。
    private void ApplyActiveUserLayer()
    {
        KeyboardLayout? activeLayer = layerState.ActiveLayer;
        if (activeLayer is not null)
            viewModel.ApplyLayout(activeLayer, config, flowKeysConfig);
        else
            ApplyDefaultUserLayout();
        ApplyLayerVisibilityPolicy();
    }

    private void ApplyDefaultUserLayout()
    {
        KeyboardLayout? defaultLayout = KeyboardLayoutCatalog.Find(
            flowKeysConfig.DefaultUserLayout ?? config.KeyboardLayoutName,
            flowKeysConfig.UserLayouts);
        if (defaultLayout is not null)
            viewModel.ApplyLayout(defaultLayout, config, flowKeysConfig);
    }

    // Kanata 层事件只负责选择同名布局，实际界面更新仍在 UI 线程完成。
    private void OnKanataLayerChanged(string layerName)
    {
        Dispatcher.InvokeAsync(() =>
        {
            KeyboardLayout? layout = KeyboardLayoutCatalog.Find(layerName, flowKeysConfig.UserLayouts);
            if (layout is null)
                return;

            viewModel.ApplyLayout(layout, config, flowKeysConfig);
            ApplyLayerVisibilityPolicy();
            if (!isVisible && !ShouldHideOnDefaultLayer())
                ShowKeyboard();
            ShowStatus($"层：{layout.Name}");
        });
    }

    private void OnKanataConnectionStateChanged(bool connected, string status)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (kanataStatusMenuItem is not null)
                kanataStatusMenuItem.Text = $"Kanata：{status}";
            if (connected)
                ShowStatus("Kanata 已连接", "●");
        });
    }

    private void OnKanataDisconnected()
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (!config.KanataEnabled)
                return;
            ApplyDefaultUserLayout();
            ApplyLayerVisibilityPolicy();
            AppLogger.Warning(nameof(MainWindow), "Kanata 断线，已恢复默认布局");
        });
    }

    private bool IsDefaultLayer()
    {
        string defaultLayoutName = (config.UseUserLayouts || config.KanataEnabled)
            ? flowKeysConfig.DefaultUserLayout ?? config.KeyboardLayoutName
            : config.KeyboardLayoutName;
        return viewModel.CurrentLayoutName.Equals(defaultLayoutName, StringComparison.OrdinalIgnoreCase);
    }

    private bool ShouldHideOnDefaultLayer() => config.HideOnDefaultLayer && IsDefaultLayer();

    // 根据“默认层隐藏”策略显示或隐藏键盘，并区分用户主动隐藏状态。
    private void ApplyLayerVisibilityPolicy()
    {
        if (ShouldHideOnDefaultLayer())
        {
            HideKeyboard(dueToDefaultLayerPolicy: true);
            return;
        }

        if (hiddenByDefaultLayerPolicy ||
            ((config.UseUserLayouts || config.KanataEnabled) && !IsDefaultLayer() && !isVisible))
            ShowKeyboard();

        ResetAutoHideTimer();
    }

    private void OnPhysicalCapsLockChanged(bool enabled)
    {
        Dispatcher.InvokeAsync(() => viewModel.SetPhysicalCapsLock(enabled));
    }

    private void OnEscapeReleased()
    {
        if (isVisible)
            Dispatcher.InvokeAsync(() => HideKeyboard());
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        ResetAutoHideTimer();
    }
}
