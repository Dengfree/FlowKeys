using FlowKeys.Infrastructure;
using System.Windows;

namespace FlowKeys.ViewModels;

/// <summary>区分普通字母、符号和不参与字符映射的功能键。</summary>
public enum KeyboardKeyKind
{
    Letter,
    Symbol,
    Special
}

/// <summary>单个屏幕按键的显示、输入值、物理绑定和状态模型。</summary>
public sealed class KeyboardKeyViewModel : ObservableObject
{
    private string displayText;
    private bool isActive;
    private bool isLocked;
    private bool isPressed;
    private string secondaryText = string.Empty;
    private string normalBackground = "#E610151D";

    public KeyboardKeyViewModel(
        string id,
        string inputValue,
        string baseText,
        KeyboardKeyKind kind,
        double width = 0,
        IReadOnlyList<string>? physicalKeys = null,
        bool showMarker = false,
        string? labelText = null,
        TextAlignment labelTextAlignment = TextAlignment.Center)
    {
        Id = id;
        InputValue = inputValue;
        BaseText = baseText;
        LabelText = labelText ?? baseText;
        LabelTextAlignment = labelTextAlignment;
        Kind = kind;
        Width = width;
        PhysicalKeys = physicalKeys ?? [];
        ShowMarker = showMarker;
        displayText = LabelText;
    }

    private KeyboardKeyViewModel(double spacerWidth)
    {
        Id = $"Spacer-{Guid.NewGuid():N}";
        InputValue = string.Empty;
        BaseText = string.Empty;
        LabelText = string.Empty;
        LabelTextAlignment = TextAlignment.Center;
        Kind = KeyboardKeyKind.Special;
        Width = spacerWidth;
        PhysicalKeys = [];
        IsSpacer = true;
        displayText = string.Empty;
    }

    public string Id { get; }
    public string InputValue { get; private set; }
    public string BaseText { get; private set; }
    public string LabelText { get; private set; }
    public TextAlignment LabelTextAlignment { get; }
    public KeyboardKeyKind Kind { get; }
    public bool IsSpecial => Kind == KeyboardKeyKind.Special;
    public bool HasSecondaryText => !string.IsNullOrEmpty(SecondaryText);
    public double Width { get; }
    public IReadOnlyList<string> PhysicalKeys { get; }
    public bool IsSpacer { get; }
    public bool ShowMarker { get; }

    public string DisplayText
    {
        get => displayText;
        set => SetProperty(ref displayText, value);
    }

    public bool IsActive
    {
        get => isActive;
        set => SetProperty(ref isActive, value);
    }

    public bool IsLocked
    {
        get => isLocked;
        set => SetProperty(ref isLocked, value);
    }

    public bool IsPressed
    {
        get => isPressed;
        set => SetProperty(ref isPressed, value);
    }

    public string SecondaryText
    {
        get => secondaryText;
        set
        {
            if (SetProperty(ref secondaryText, value))
                OnPropertyChanged(nameof(HasSecondaryText));
        }
    }

    public string NormalBackground
    {
        get => normalBackground;
        set => SetProperty(ref normalBackground, value);
    }

    // 布局切换时同时更新显示基础文本和实际输入值。
    public void SetLayoutText(string text)
    {
        BaseText = text;
        InputValue = text == " " ? "Space" : text;
        LabelText = text;
        OnPropertyChanged(nameof(BaseText));
        OnPropertyChanged(nameof(InputValue));
        OnPropertyChanged(nameof(LabelText));
    }

    public static KeyboardKeyViewModel Spacer(double width) => new(width);
}

/// <summary>供界面逐行渲染动态键盘的只读行模型。</summary>
public sealed class KeyboardRowViewModel
{
    public KeyboardRowViewModel(IReadOnlyList<KeyboardKeyViewModel> keys)
    {
        Keys = keys;
    }

    public IReadOnlyList<KeyboardKeyViewModel> Keys { get; }
}
