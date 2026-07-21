namespace FlowKeys.Models;

/// <summary>键盘布局定义；Trigger 和 Type 用于 held/toggle 用户层。</summary>
public sealed class KeyboardLayout
{
    public string Name { get; set; } = "QWERTY";
    public List<List<string>> Keys { get; set; } = [];
    public string? Trigger { get; set; }
    public string? Type { get; set; }
    public bool Foreign { get; set; }
    public bool Wide { get; set; }
    public bool Full { get; set; }
}

/// <summary>提供内置布局，并统一查找内置和用户自定义布局。</summary>
public static class KeyboardLayoutCatalog
{
    public static IReadOnlyList<KeyboardLayout> BuiltIn { get; } =
    [
        Create("QWERTY",
            ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]"],
            ["A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'"],
            ["Z", "X", "C", "V", "B", "N", "M", ",", ".", "/"]),
        FromRows("QWERTY Full",
            [["Escape", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12"],
             ["`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "Backspace"],
             ["Tab", "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]", "\\"],
             ["CapsLock", "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'", "Enter"],
             ["LShift", "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/", "RShift"],
             ["LControl", "Win", "LAlt", "Space", "RAlt", "Fn", "RControl"]],
            full: true),
        Create("Colemak",
            ["Q", "W", "F", "P", "G", "J", "L", "U", "Y", ";", "[", "]"],
            ["A", "R", "S", "T", "D", "H", "N", "E", "I", "O", "'"],
            ["Z", "X", "C", "V", "B", "K", "M", ",", ".", "/"]),
        Create("Dvorak",
            ["'", ",", ".", "P", "Y", "F", "G", "C", "R", "L", "/", "="],
            ["A", "O", "E", "U", "I", "D", "H", "T", "N", "S", "-"],
            [";", "Q", "J", "K", "X", "B", "M", "W", "V", "Z"]),
        Create("Colemak-DH",
            ["Q", "W", "F", "P", "B", "J", "L", "U", "Y", ";", "[", "]"],
            ["A", "R", "S", "T", "G", "M", "N", "E", "I", "O", "'"],
            ["X", "C", "D", "V", "Z", "K", "H", ",", ".", "/"]),
        Create("Workman",
            ["Q", "D", "R", "W", "B", "J", "F", "U", "P", ";", "[", "]"],
            ["A", "S", "H", "T", "G", "Y", "N", "E", "O", "I", "'"],
            ["Z", "X", "M", "C", "V", "K", "L", ",", ".", "/"])
    ];

    public static KeyboardLayout QwertyForeign { get; } = FromRows("QWERTY (Foreign)",
        [["`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "BSPC"],
         ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]", "\\"],
         ["A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'"],
         ["Z", "X", "C", "V", "B", "N", "M", ",", ".", "/"], [" "]]);

    // 用户布局优先于同名内置布局，便于覆盖默认定义。
    public static KeyboardLayout? Find(string? name, IEnumerable<KeyboardLayout>? userLayouts = null) =>
        userLayouts?.FirstOrDefault(layout => layout.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? BuiltIn.FirstOrDefault(layout => layout.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static KeyboardLayout Create(
        string name,
        string[] top,
        string[] home,
        string[] bottom) => new()
        {
            Name = name,
            Keys =
            [
                ["`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "BSPC"],
                [.. top],
                [.. home],
                [.. bottom],
                [" "]
            ]
        };

    private static KeyboardLayout FromRows(
        string name,
        List<List<string>> keys,
        bool foreign = false,
        bool wide = false,
        bool full = false) => new()
        {
            Name = name,
            Keys = keys,
            Foreign = foreign,
            Wide = wide,
            Full = full
        };
}