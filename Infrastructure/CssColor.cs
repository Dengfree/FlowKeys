using System.Globalization;

namespace FlowKeys.Infrastructure;

/// <summary>规范化 CSS 十六进制颜色，并在 CSS RGBA 与 WPF ARGB 之间转换。</summary>
public static class CssColor
{
    public const string DefaultKeyBackground = "#10151DE6";
    public const string DefaultKeyText = "#FAFBFEFF";

    public static string Normalize(string? color, string fallback)
    {
        string value = color?.Trim().TrimStart('#') ?? string.Empty;
        value = value.Length switch
        {
            3 => string.Concat(value.Select(character => $"{character}{character}")) + "FF",
            4 => string.Concat(value.Select(character => $"{character}{character}")),
            6 => value + "FF",
            8 => value,
            _ => string.Empty
        };

        return value.Length == 8 && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)
            ? $"#{value.ToUpperInvariant()}"
            : NormalizeFallback(fallback);
    }

    public static string FromWpf(string? color, string fallback)
    {
        string value = color?.Trim().TrimStart('#') ?? string.Empty;
        if (value.Length == 8 && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
            return $"#{value[2..].ToUpperInvariant()}{value[..2].ToUpperInvariant()}";
        if (value.Length == 6 && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
            return $"#{value.ToUpperInvariant()}FF";
        return Normalize(fallback, fallback);
    }

    public static string ToWpf(string? color, string fallback)
    {
        string value = Normalize(color, fallback)[1..];
        return $"#{value[6..]}{value[..6]}";
    }

    public static byte GetAlpha(string? color, string fallback)
    {
        string value = Normalize(color, fallback);
        return byte.Parse(value.AsSpan(7, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    public static string WithAlpha(string? color, byte alpha, string fallback)
    {
        string value = Normalize(color, fallback);
        return $"{value[..7]}{alpha:X2}";
    }

    private static string NormalizeFallback(string fallback)
    {
        string value = fallback.Trim().TrimStart('#').ToUpperInvariant();
        return value.Length == 8 ? $"#{value}" : "#000000FF";
    }
}
