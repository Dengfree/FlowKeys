using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using NativeMethods = FlowKeys.Infrastructure.WinApi;

namespace FlowKeys.Services;

/// <summary>把屏幕键盘点击转换为发送到原前台窗口的 Win32 键盘输入。</summary>
public sealed class KeyboardInputService : IKeyboardInputService
{
    private enum DispatchMode
    {
        Gui
    }

    private static readonly Dictionary<char, char> ShiftSymbolMap = new()
    {
        ['`'] = '~', ['1'] = '!', ['2'] = '@', ['3'] = '#', ['4'] = '$',
        ['5'] = '%', ['6'] = '^', ['7'] = '&', ['8'] = '*', ['9'] = '(',
        ['0'] = ')', ['-'] = '_', ['='] = '+', ['['] = '{', [']'] = '}',
        ['\\'] = '|', [';'] = ':', ['\''] = '"', [','] = '<', ['.'] = '>',
        ['/'] = '?'
    };

    private IntPtr keyboardWindowHandle;
    private IntPtr lastForegroundWindow;

    public void SetKeyboardWindowHandle(IntPtr windowHandle)
    {
        keyboardWindowHandle = windowHandle;
    }

    // 发送普通字符或常用特殊键，并根据目标窗口选择输入策略。
    public void SendKey(string key, bool shiftActive, bool capsLock, bool physicalShiftPressed)
    {
        DispatchMode mode = ResolveTarget(out IntPtr targetWindow, out string targetClassName);
        LogInputTarget(key, targetWindow, targetClassName, mode);

        switch (key)
        {
            case "Back":
                SendVirtualKey(NativeMethods.VK_BACK);
                return;
            case "Tab":
                SendVirtualKey(NativeMethods.VK_TAB);
                return;
            case "Enter":
                SendVirtualKey(NativeMethods.VK_RETURN);
                return;
            case "Space":
                SendVirtualKey(NativeMethods.VK_SPACE);
                return;
        }

        if (key.Length != 1)
            return;

        char character = key[0];
        if (!char.IsLetter(character) && shiftActive && ShiftSymbolMap.TryGetValue(character, out char shiftedCharacter))
            character = shiftedCharacter;

        SendGuiCharacter(character, shiftActive, physicalShiftPressed);
    }

    // 发送一次完整的虚拟键按下和释放序列。
    public void SendVirtualKey(byte virtualKey)
    {
        uint keyDownResult = NativeMethods.SendKeyboardInput(virtualKey, 0);
        int keyDownError = Marshal.GetLastWin32Error();
        uint keyUpResult = NativeMethods.SendKeyboardInput(virtualKey, NativeMethods.KEYEVENTF_KEYUP);
        int keyUpError = Marshal.GetLastWin32Error();
        LogSendInputFailure($"VK 0x{virtualKey:X2}", keyDownResult, keyDownError, keyUpResult, keyUpError);
    }

    // 修饰键需要保持按下状态，因此由调用方明确传入按下或释放。
    public void SetModifier(byte virtualKey, bool pressed)
    {
        uint result = NativeMethods.SendKeyboardInput(virtualKey, pressed ? 0 : NativeMethods.KEYEVENTF_KEYUP);
        if (result == 0)
            AppLogger.Warning(nameof(KeyboardInputService),
                $"修饰键注入失败：VK=0x{virtualKey:X2}，状态={(pressed ? "按下" : "释放")}，Win32Error={Marshal.GetLastWin32Error()}");
    }

    // 主窗口不激活时记录实际输入目标，并确保终端窗口仍是实际前台窗口。
    private DispatchMode ResolveTarget(out IntPtr targetWindow, out string className)
    {
        targetWindow = NativeMethods.GetForegroundWindow();
        if (targetWindow != IntPtr.Zero && targetWindow != keyboardWindowHandle)
            lastForegroundWindow = targetWindow;
        else
            targetWindow = lastForegroundWindow;

        if (targetWindow == IntPtr.Zero)
        {
            className = string.Empty;
            return DispatchMode.Gui;
        }

        className = GetWindowClassName(targetWindow);

        // Windows Terminal 和经典控制台都使用虚拟键 SendInput。
        // PowerShell/PSReadLine 可能不会处理 KEYEVENTF_UNICODE 产生的 VK_PACKET。
        return DispatchMode.Gui;
    }

    private static void SendUnicodeCharacter(char character)
    {
        uint keyDownResult = NativeMethods.SendUnicodeInput(character, 0);
        int keyDownError = Marshal.GetLastWin32Error();
        uint keyUpResult = NativeMethods.SendUnicodeInput(character, NativeMethods.KEYEVENTF_KEYUP);
        int keyUpError = Marshal.GetLastWin32Error();
        LogSendInputFailure($"Unicode U+{(int)character:X4}", keyDownResult, keyDownError, keyUpResult, keyUpError);
    }

    private static void LogSendInputFailure(
        string input,
        uint keyDownResult,
        int keyDownError,
        uint keyUpResult,
        int keyUpError)
    {
        if (keyDownResult != 0 && keyUpResult != 0)
            return;

        AppLogger.Warning(nameof(KeyboardInputService),
            $"SendInput 失败：{input}，按下={keyDownResult}/错误={keyDownError}，释放={keyUpResult}/错误={keyUpError}。错误为 0 时也可能是 UIPI 权限级别拦截。");
    }

    private static void LogInputTarget(string key, IntPtr targetWindow, string className, DispatchMode mode)
    {
        string processName = "未知";
        if (targetWindow != IntPtr.Zero)
        {
            NativeMethods.GetWindowThreadProcessId(targetWindow, out uint processId);
            try
            {
                processName = Process.GetProcessById((int)processId).ProcessName;
            }
            catch (ArgumentException)
            {
                processName = $"PID {processId}";
            }
        }

        AppLogger.Info(nameof(KeyboardInputService),
            $"点击输入：键={key}，目标=0x{targetWindow.ToInt64():X}，进程={processName}，窗口类={className}，路径={mode}");
    }

    private static string GetWindowClassName(IntPtr windowHandle)
    {
        var className = new StringBuilder(256);
        NativeMethods.GetClassName(windowHandle, className, className.Capacity);
        return className.ToString();
    }

    // GUI 应用优先使用虚拟键；无法映射的字符退回 WM_CHAR。
    private static void SendGuiCharacter(char character, bool shiftActive, bool physicalShiftPressed)
    {
        short keyScan = NativeMethods.VkKeyScan(character);
        if (keyScan == -1)
        {
            if (!IsCommandModifierPressed())
                SendUnicodeCharacter(character);
            return;
        }

        byte virtualKey = (byte)(keyScan & 0xFF);
        bool needsShift = char.IsLetter(character)
            ? shiftActive && !physicalShiftPressed
            : ((keyScan >> 8) & 1) != 0 && !physicalShiftPressed;

        if (char.IsLetter(character))
            virtualKey = (byte)(NativeMethods.VkKeyScan(char.ToLower(character)) & 0xFF);

        if (needsShift)
            NativeMethods.SendKeyboardInput(NativeMethods.VK_SHIFT, 0);

        uint keyDownResult = NativeMethods.SendKeyboardInput(virtualKey, 0);
        int keyDownError = Marshal.GetLastWin32Error();
        uint keyUpResult = NativeMethods.SendKeyboardInput(virtualKey, NativeMethods.KEYEVENTF_KEYUP);
        int keyUpError = Marshal.GetLastWin32Error();
        LogSendInputFailure($"VK 0x{virtualKey:X2}", keyDownResult, keyDownError, keyUpResult, keyUpError);

        if (needsShift)
            NativeMethods.SendKeyboardInput(NativeMethods.VK_SHIFT, NativeMethods.KEYEVENTF_KEYUP);
    }

    private static bool IsCommandModifierPressed() =>
        IsPressed(NativeMethods.VK_CONTROL) ||
        IsPressed(NativeMethods.VK_MENU) ||
        IsPressed(NativeMethods.VK_LWIN) ||
        IsPressed(NativeMethods.VK_RWIN);

    private static bool IsPressed(int virtualKey) =>
        (NativeMethods.GetKeyState(virtualKey) & 0x8000) != 0;
}
