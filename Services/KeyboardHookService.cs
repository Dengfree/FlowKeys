using System.Diagnostics;
using System.Runtime.InteropServices;
using NativeMethods = FlowKeys.Infrastructure.WinApi;

namespace FlowKeys.Services;

/// <summary>应用启动时读取到的物理键盘锁定键和修饰键状态。</summary>
public readonly record struct PhysicalKeyboardState(
    bool CapsLock,
    bool ShiftPressed,
    bool CtrlPressed,
    bool AltPressed,
    bool WinPressed);

/// <summary>向界面报告全局物理键盘按下与释放事件。</summary>
public interface IKeyboardHookService : IDisposable
{
    event Action<int, bool>? KeyStateChanged;
    event Action<int, bool>? ModifierChanged;
    event Action<bool>? CapsLockChanged;
    event Action? EscapeReleased;

    PhysicalKeyboardState ReadCurrentState();
    void Start();
    void Stop();
}

/// <summary>基于 WH_KEYBOARD_LL 的只读全局键盘钩子。</summary>
public sealed class KeyboardHookService : IKeyboardHookService
{
    private readonly NativeMethods.LowLevelKeyboardProc callback;
    private IntPtr hookHandle;

    public KeyboardHookService()
    {
        callback = HookCallback;
    }

    public event Action<int, bool>? KeyStateChanged;
    public event Action<int, bool>? ModifierChanged;
    public event Action<bool>? CapsLockChanged;
    public event Action? EscapeReleased;

    public PhysicalKeyboardState ReadCurrentState() => new(
        IsToggled(NativeMethods.VK_CAPITAL),
        IsPressed(NativeMethods.VK_SHIFT),
        IsPressed(NativeMethods.VK_CONTROL),
        IsPressed(NativeMethods.VK_MENU),
        IsPressed(NativeMethods.VK_LWIN) || IsPressed(NativeMethods.VK_RWIN));

    // 安装低级键盘钩子；重复启动不会重复注册。
    public void Start()
    {
        if (hookHandle != IntPtr.Zero)
            return;

        using Process process = Process.GetCurrentProcess();
        using ProcessModule module = process.MainModule!;
        hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            callback,
            NativeMethods.GetModuleHandle(module.ModuleName),
            0);
    }

    // 卸载钩子，必须在应用退出时调用以释放系统资源。
    public void Stop()
    {
        if (hookHandle == IntPtr.Zero)
            return;

        NativeMethods.UnhookWindowsHookEx(hookHandle);
        hookHandle = IntPtr.Zero;
    }

    public void Dispose() => Stop();

    // 忽略 SendInput 产生的注入事件，防止虚拟按键被再次当作物理输入处理。
    private IntPtr HookCallback(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && IsKeyboardMessage(message))
        {
            var details = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(data);
            if ((details.flags & NativeMethods.LLKHF_INJECTED) == 0)
            {
                bool isKeyDown = message == (IntPtr)NativeMethods.WM_KEYDOWN ||
                                 message == (IntPtr)NativeMethods.WM_SYSKEYDOWN;
                int virtualKey = (int)details.vkCode;
                KeyStateChanged?.Invoke(virtualKey, isKeyDown);

                if (IsModifier(virtualKey))
                    ModifierChanged?.Invoke(virtualKey, isKeyDown);
                else if (virtualKey == NativeMethods.VK_CAPITAL && !isKeyDown)
                    CapsLockChanged?.Invoke(IsToggled(NativeMethods.VK_CAPITAL));
                else if (virtualKey == NativeMethods.VK_ESCAPE && !isKeyDown)
                    EscapeReleased?.Invoke();
            }
        }

        return NativeMethods.CallNextHookEx(hookHandle, code, message, data);
    }

    private static bool IsKeyboardMessage(IntPtr message) =>
        message == (IntPtr)NativeMethods.WM_KEYDOWN ||
        message == (IntPtr)NativeMethods.WM_SYSKEYDOWN ||
        message == (IntPtr)NativeMethods.WM_KEYUP ||
        message == (IntPtr)NativeMethods.WM_SYSKEYUP;

    private static bool IsModifier(int virtualKey) => virtualKey is
        NativeMethods.VK_SHIFT or NativeMethods.VK_LSHIFT or NativeMethods.VK_RSHIFT or
        NativeMethods.VK_CONTROL or NativeMethods.VK_LCONTROL or NativeMethods.VK_RCONTROL or
        NativeMethods.VK_MENU or NativeMethods.VK_LMENU or NativeMethods.VK_RMENU or
        NativeMethods.VK_LWIN or NativeMethods.VK_RWIN;

    private static bool IsPressed(int virtualKey) =>
        (NativeMethods.GetKeyState(virtualKey) & 0x8000) != 0;

    private static bool IsToggled(int virtualKey) =>
        (NativeMethods.GetKeyState(virtualKey) & 0x0001) != 0;
}
