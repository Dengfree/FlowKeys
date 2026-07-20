using System.Windows.Input;
using FlowKeys.Models;
using NativeMethods = FlowKeys.Infrastructure.WinApi;

namespace FlowKeys.Services;

/// <summary>定义系统级快捷键的注册和释放操作。</summary>
public interface IGlobalHotkeyService : IDisposable
{
    bool Register(IntPtr windowHandle, int hotkeyId, HotkeyConfig hotkey);
    void Unregister(int hotkeyId);
    void UnregisterAll();
}

/// <summary>封装 Win32 RegisterHotKey，并跟踪由本应用成功注册的 ID。</summary>
public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    private IntPtr windowHandle;
    private readonly HashSet<int> registeredHotkeyIds = [];

    // 同一 ID 注册前先解除旧组合，确保设置修改后可以安全重注册。
    public bool Register(IntPtr windowHandle, int hotkeyId, HotkeyConfig hotkey)
    {
        Unregister(hotkeyId);

        this.windowHandle = windowHandle;

        uint modifiers = 0;
        if (hotkey.Ctrl) modifiers |= NativeMethods.MOD_CONTROL;
        if (hotkey.Shift) modifiers |= NativeMethods.MOD_SHIFT;
        if (hotkey.Alt) modifiers |= NativeMethods.MOD_ALT;
        if (hotkey.Win) modifiers |= NativeMethods.MOD_WIN;

        uint virtualKey = (uint)KeyInterop.VirtualKeyFromKey(hotkey.Key);
        bool registered = NativeMethods.RegisterHotKey(windowHandle, hotkeyId, modifiers, virtualKey);
        if (registered)
            registeredHotkeyIds.Add(hotkeyId);
        return registered;
    }

    // 仅释放本服务确认注册成功的快捷键，避免重复调用 Win32 API。
    public void Unregister(int hotkeyId)
    {
        if (!registeredHotkeyIds.Remove(hotkeyId))
            return;

        NativeMethods.UnregisterHotKey(windowHandle, hotkeyId);
    }

    public void UnregisterAll()
    {
        foreach (int hotkeyId in registeredHotkeyIds.ToArray())
            Unregister(hotkeyId);
    }

    public void Dispose() => UnregisterAll();
}
