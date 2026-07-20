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
        Create("Colemak-DH Matrix",
            ["Q", "W", "F", "P", "B", "J", "L", "U", "Y", ";", "[", "]"],
            ["A", "R", "S", "T", "G", "M", "N", "E", "I", "O", "'"],
            ["Z", "X", "C", "D", "V", "K", "H", ",", ".", "/"]),
        Create("Canaria",
            ["W", "L", "Y", "P", "K", "Z", "J", "O", "U", ";", "[", "]"],
            ["C", "R", "S", "T", "B", "F", "N", "E", "I", "A", "'"],
            ["X", "V", "D", "G", "Q", "M", "H", "/", ",", "."]),
        Create("Canary",
            ["W", "L", "Y", "P", "K", "Z", "X", "O", "U", ";", "[", "]"],
            ["C", "R", "S", "T", "B", "F", "N", "E", "I", "A", "'"],
            ["J", "V", "D", "G", "Q", "M", "H", "/", ",", "."]),
        Create("Canary Matrix",
            ["W", "L", "Y", "P", "B", "Z", "F", "O", "U", "'", "[", "]"],
            ["C", "R", "S", "T", "G", "M", "N", "E", "I", "A", ";"],
            ["Q", "J", "V", "D", "K", "X", "H", "/", ",", "."]),
        Create("Engram",
            ["B", "Y", "O", "U", "'", "\"", "L", "D", "W", "V", "Z", "#"],
            ["C", "I", "E", "A", ",", ".", "H", "T", "S", "N", "Q"],
            ["G", "X", "J", "K", "-", "?", "R", "M", "F", "P"]),
        Create("Focal",
            ["V", "L", "H", "G", "K", "Q", "F", "O", "U", "J", "[", "]"],
            ["S", "R", "N", "T", "B", "Y", "C", "A", "E", "I", "/"],
            ["Z", "X", "M", "D", "P", "'", "W", ".", ";", ","]),
        Create("Gallium",
            ["B", "L", "D", "C", "V", "J", "Y", "O", "U", ",", "[", "]"],
            ["N", "R", "T", "S", "G", "P", "H", "A", "E", "I", "/"],
            ["X", "Q", "M", "W", "Z", "K", "F", "'", ";", "."]),
        Create("Gallium V2",
            ["B", "L", "D", "C", "V", "J", "F", "O", "U", ",", "[", "]"],
            ["N", "R", "T", "S", "G", "Y", "H", "A", "E", "I", "/"],
            ["X", "Q", "M", "W", "Z", "K", "P", "'", ";", "."]),
        Create("Graphite",
            ["B", "L", "D", "W", "Z", "'", "F", "O", "U", "J", ";", "="],
            ["N", "R", "T", "S", "G", "Y", "H", "A", "E", "I", ","],
            ["Q", "X", "M", "C", "V", "K", "P", ".", "-", "/"]),
        Create("Halmak",
            ["W", "L", "R", "B", "Z", ";", "Q", "U", "D", "J", "[", "]"],
            ["S", "H", "N", "T", ",", ".", "A", "E", "O", "I", "'"],
            ["F", "M", "V", "C", "/", "G", "P", "X", "K", "Y"]),
        Create("Hands Down",
            ["Q", "C", "H", "P", "V", "K", "Y", "O", "J", "/", "[", "]"],
            ["R", "S", "N", "T", "G", "W", "U", "E", "I", "A", ";"],
            ["X", "M", "L", "D", "B", "Z", "F", "'", ",", "."]),
        Create("NERPS",
            ["X", "L", "D", "P", "V", "Z", "K", "O", "U", ";", "[", "]"],
            ["N", "R", "T", "S", "G", "Y", "H", "E", "I", "A", "/"],
            ["J", "M", "C", "W", "Q", "B", "F", "'", ",", "."]),
        Create("Norman",
            ["Q", "W", "D", "F", "K", "J", "U", "R", "L", ";", "[", "]"],
            ["A", "S", "E", "T", "G", "Y", "N", "I", "O", "H", "'"],
            ["Z", "X", "C", "V", "B", "P", "M", ",", ".", "/"]),
        Create("Sturdy",
            ["V", "M", "L", "C", "P", "X", "F", "O", "U", "J", "[", "]"],
            ["S", "T", "R", "D", "Y", ".", "N", "A", "E", "I", "/"],
            ["Z", "K", "Q", "G", "W", "B", "H", "'", ";", ","]),
        Create("Sturdy Angle",
            ["V", "M", "L", "C", "P", "X", "F", "O", "U", "J", "[", "]"],
            ["S", "T", "R", "D", "Y", ".", "N", "A", "E", "I", "/"],
            ["K", "Q", "G", "W", "Z", "B", "H", "'", ";", ","]),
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