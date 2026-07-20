using FlowKeys.Models;
using FlowKeys.Services;

namespace FlowKeys.Tests;

internal sealed class TemporaryDirectory : IDisposable
{
    public TemporaryDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FlowKeys.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        if (Directory.Exists(Path))
            Directory.Delete(Path, recursive: true);
    }
}

internal sealed class RecordingConfigService : IConfigService
{
    public AppConfig? SavedConfig { get; private set; }

    public AppConfig Load() => SavedConfig ?? new AppConfig();

    public void Save(AppConfig config) => SavedConfig = config;
}

internal sealed class RecordingKeyboardInputService : IKeyboardInputService
{
    public List<string> SentKeys { get; } = [];
    public List<byte> SentVirtualKeys { get; } = [];
    public List<(byte Key, bool Pressed)> ModifierChanges { get; } = [];

    public void SetKeyboardWindowHandle(IntPtr windowHandle)
    {
    }

    public void SendKey(string key, bool shiftActive, bool capsLock, bool physicalShiftPressed) =>
        SentKeys.Add($"{key}:{shiftActive}:{capsLock}:{physicalShiftPressed}");

    public void SendVirtualKey(byte virtualKey) => SentVirtualKeys.Add(virtualKey);

    public void SetModifier(byte virtualKey, bool pressed) => ModifierChanges.Add((virtualKey, pressed));
}
