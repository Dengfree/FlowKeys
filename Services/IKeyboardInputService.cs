namespace FlowKeys.Services;

public interface IKeyboardInputService
{
    void SetKeyboardWindowHandle(IntPtr windowHandle);
    void SendKey(string key, bool shiftActive, bool capsLock, bool physicalShiftPressed);
    void SendVirtualKey(byte virtualKey);
    void SetModifier(byte virtualKey, bool pressed);
}
