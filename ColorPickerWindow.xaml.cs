using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using FlowKeys.Infrastructure;
using MediaColor = System.Windows.Media.Color;
using WindowsPoint = System.Windows.Point;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace FlowKeys;

/// <summary>应用内 RGBA 颜色编辑器，使用 CSS #RRGGBBAA 作为输入和输出格式。</summary>
public partial class ColorPickerWindow : Window
{
    private bool updatingControls;
    private bool selectingSaturationValue;
    private bool selectingHue;
    private bool selectingAlpha;
    private double hue;
    private double saturation;
    private double value;
    private byte alpha;

    public ColorPickerWindow(string initialCssColor)
    {
        InitializeComponent();
        LoadCssColor(initialCssColor);
        Loaded += (_, _) => UpdateMarkers();
        HueArea.SizeChanged += (_, _) => UpdateColorBarMarkers();
        AlphaArea.SizeChanged += (_, _) => UpdateColorBarMarkers();
    }

    public string SelectedCssColor { get; private set; } = CssColor.DefaultKeyBackground;
    public event Action<string>? SelectedColorChanged;

    private void LoadCssColor(string color)
    {
        string normalized = CssColor.Normalize(color, CssColor.DefaultKeyBackground);
        byte red = ParseByte(normalized, 1);
        byte green = ParseByte(normalized, 3);
        byte blue = ParseByte(normalized, 5);
        alpha = ParseByte(normalized, 7);
        RgbToHsv(red, green, blue, out hue, out saturation, out value);
        UpdateControls(red, green, blue);
    }

    private void UpdateControls(byte red, byte green, byte blue)
    {
        updatingControls = true;
        try
        {
            RedTextBox.Text = red.ToString(CultureInfo.InvariantCulture);
            GreenTextBox.Text = green.ToString(CultureInfo.InvariantCulture);
            BlueTextBox.Text = blue.ToString(CultureInfo.InvariantCulture);
            AlphaTextBox.Text = alpha.ToString(CultureInfo.InvariantCulture);
            string selectedCssColor = $"#{red:X2}{green:X2}{blue:X2}{alpha:X2}";
            bool colorChanged = !SelectedCssColor.Equals(selectedCssColor, StringComparison.Ordinal);
            SelectedCssColor = selectedCssColor;
            HexTextBox.Text = SelectedCssColor;

            MediaColor opaqueColor = MediaColor.FromRgb(red, green, blue);
            CurrentColorPreview.Background = new SolidColorBrush(MediaColor.FromArgb(alpha, red, green, blue));
            HueBaseRectangle.Fill = new SolidColorBrush(HsvToColor(hue, 1, 1));
            AlphaGradientRectangle.Fill = new LinearGradientBrush(
                MediaColor.FromArgb(0, red, green, blue),
                opaqueColor,
                new WindowsPoint(0, 0.5),
                new WindowsPoint(1, 0.5));
            UpdateMarkers();
            if (colorChanged)
                SelectedColorChanged?.Invoke(SelectedCssColor);
        }
        finally
        {
            updatingControls = false;
        }
    }

    private void UpdateFromHsv()
    {
        MediaColor color = HsvToColor(hue, saturation, value);
        UpdateControls(color.R, color.G, color.B);
    }

    private void UpdateSaturationValueMarker()
    {
        if (!IsLoaded || SaturationValueArea.ActualWidth <= 0 || SaturationValueArea.ActualHeight <= 0)
            return;

        double x = saturation * SaturationValueArea.ActualWidth - SaturationValueMarker.Width / 2;
        double y = (1 - value) * SaturationValueArea.ActualHeight - SaturationValueMarker.Height / 2;
        System.Windows.Controls.Canvas.SetLeft(SaturationValueMarker, x);
        System.Windows.Controls.Canvas.SetTop(SaturationValueMarker, y);
    }

    private void UpdateMarkers()
    {
        UpdateSaturationValueMarker();
        UpdateColorBarMarkers();
    }

    private void UpdateColorBarMarkers()
    {
        if (!IsLoaded)
            return;

        if (HueArea.ActualHeight > 0)
        {
            double y = hue / 360 * HueArea.ActualHeight - HueMarker.Height / 2;
            System.Windows.Controls.Canvas.SetLeft(HueMarker, (HueArea.ActualWidth - HueMarker.Width) / 2);
            System.Windows.Controls.Canvas.SetTop(HueMarker, Math.Clamp(y, -HueMarker.Height / 2, HueArea.ActualHeight - HueMarker.Height / 2));
        }

        if (AlphaArea.ActualWidth > 0)
        {
            double x = alpha / 255d * AlphaArea.ActualWidth - AlphaMarker.Width / 2;
            System.Windows.Controls.Canvas.SetLeft(AlphaMarker, Math.Clamp(x, -AlphaMarker.Width / 2, AlphaArea.ActualWidth - AlphaMarker.Width / 2));
            System.Windows.Controls.Canvas.SetTop(AlphaMarker, (AlphaArea.ActualHeight - AlphaMarker.Height) / 2);
        }
    }

    private void UpdateSaturationValue(WindowsPoint position)
    {
        saturation = Math.Clamp(position.X / Math.Max(1, SaturationValueArea.ActualWidth), 0, 1);
        value = 1 - Math.Clamp(position.Y / Math.Max(1, SaturationValueArea.ActualHeight), 0, 1);
        UpdateFromHsv();
    }

    private void SaturationValueArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        selectingSaturationValue = true;
        SaturationValueArea.CaptureMouse();
        UpdateSaturationValue(e.GetPosition(SaturationValueArea));
    }

    private void SaturationValueArea_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (selectingSaturationValue && e.LeftButton == MouseButtonState.Pressed)
            UpdateSaturationValue(e.GetPosition(SaturationValueArea));
    }

    private void SaturationValueArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!selectingSaturationValue)
            return;

        selectingSaturationValue = false;
        SaturationValueArea.ReleaseMouseCapture();
        UpdateSaturationValue(e.GetPosition(SaturationValueArea));
    }

    private void UpdateHue(WindowsPoint position)
    {
        hue = Math.Clamp(position.Y / Math.Max(1, HueArea.ActualHeight), 0, 1) * 360;
        UpdateFromHsv();
    }

    private void HueArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        selectingHue = true;
        HueArea.CaptureMouse();
        UpdateHue(e.GetPosition(HueArea));
    }

    private void HueArea_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (selectingHue && e.LeftButton == MouseButtonState.Pressed)
            UpdateHue(e.GetPosition(HueArea));
    }

    private void HueArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!selectingHue)
            return;

        selectingHue = false;
        HueArea.ReleaseMouseCapture();
        UpdateHue(e.GetPosition(HueArea));
    }

    private void UpdateAlpha(WindowsPoint position)
    {
        double ratio = Math.Clamp(position.X / Math.Max(1, AlphaArea.ActualWidth), 0, 1);
        alpha = (byte)Math.Round(ratio * 255);
        UpdateFromHsv();
    }

    private void AlphaArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        selectingAlpha = true;
        AlphaArea.CaptureMouse();
        UpdateAlpha(e.GetPosition(AlphaArea));
    }

    private void AlphaArea_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (selectingAlpha && e.LeftButton == MouseButtonState.Pressed)
            UpdateAlpha(e.GetPosition(AlphaArea));
    }

    private void AlphaArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!selectingAlpha)
            return;

        selectingAlpha = false;
        AlphaArea.ReleaseMouseCapture();
        UpdateAlpha(e.GetPosition(AlphaArea));
    }

    private void ChannelTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (updatingControls ||
            !TryReadByte(RedTextBox.Text, out byte red) ||
            !TryReadByte(GreenTextBox.Text, out byte green) ||
            !TryReadByte(BlueTextBox.Text, out byte blue) ||
            !TryReadByte(AlphaTextBox.Text, out byte newAlpha))
            return;

        alpha = newAlpha;
        RgbToHsv(red, green, blue, out hue, out saturation, out value);
        UpdateControls(red, green, blue);
    }

    private void HexTextBox_KeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        ApplyHexText();
        e.Handled = true;
    }

    private void HexTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => ApplyHexText();

    private void ApplyHexText()
    {
        string normalized = CssColor.Normalize(HexTextBox.Text, SelectedCssColor);
        LoadCssColor(normalized);
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyHexText();
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private static bool TryReadByte(string text, out byte value) =>
        byte.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

    private static byte ParseByte(string cssColor, int startIndex) =>
        byte.Parse(cssColor.AsSpan(startIndex, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static void RgbToHsv(byte red, byte green, byte blue, out double h, out double s, out double v)
    {
        double r = red / 255d;
        double g = green / 255d;
        double b = blue / 255d;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        h = delta == 0 ? 0
            : max == r ? 60 * (((g - b) / delta) % 6)
            : max == g ? 60 * (((b - r) / delta) + 2)
            : 60 * (((r - g) / delta) + 4);
        if (h < 0)
            h += 360;
        s = max == 0 ? 0 : delta / max;
        v = max;
    }

    private static MediaColor HsvToColor(double h, double s, double v)
    {
        double chroma = v * s;
        double x = chroma * (1 - Math.Abs((h / 60) % 2 - 1));
        double m = v - chroma;
        (double r, double g, double b) = h switch
        {
            < 60 => (chroma, x, 0d),
            < 120 => (x, chroma, 0d),
            < 180 => (0d, chroma, x),
            < 240 => (0d, x, chroma),
            < 300 => (x, 0d, chroma),
            _ => (chroma, 0d, x)
        };

        return MediaColor.FromRgb(
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }
}
