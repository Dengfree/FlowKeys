using System.Windows;
using System.Windows.Controls;
using FlowKeys.Models;
using FlowKeys.Services;
using FlowKeys.ViewModels;

namespace FlowKeys.Tests;

[TestClass]
public sealed class WpfSmokeTests
{
    [TestMethod]
    public void MainWindowLoadsTransparentNonActivatingVisualStructure()
    {
        var window = new MainWindow();
        try
        {
            Assert.IsTrue(window.AllowsTransparency);
            Assert.IsFalse(window.ShowInTaskbar);
            Assert.AreEqual(WindowStyle.None, window.WindowStyle);
            Assert.AreEqual(SizeToContent.WidthAndHeight, window.SizeToContent);
            Assert.IsTrue(window.DataContext is MainWindowViewModel);
            Assert.IsNotNull(window.Icon);
            Assert.IsNotNull(window.Content);
            var root = (Grid)window.Content;
            Assert.IsTrue(root.Background.Opacity > 0);
            Assert.IsTrue(root.LayoutTransform is System.Windows.Media.ScaleTransform);
        }
        finally
        {
            window.Cleanup();
        }
    }

    [TestMethod]
    public void SettingsWindowLoadsAllConfigurationPages()
    {
        using var temporary = new TemporaryDirectory();
        var window = new SettingsWindow(
            new AppConfig(),
            new RecordingConfigService(),
            new FlowKeysConfigService(temporary.File("flowkeys_config.json")));
        try
        {
            Assert.IsTrue(window.DataContext is SettingsWindowViewModel);
            Assert.IsNotNull(window.Icon);
            var root = (Grid)window.Content;
            System.Windows.Controls.TabControl navigation = root.Children
                .OfType<System.Windows.Controls.TabControl>()
                .Single();
            Assert.AreEqual(10, navigation.Items.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [TestMethod]
    public void SettingsWindowForwardsLightweightColorPreview()
    {
        using var temporary = new TemporaryDirectory();
        string? previewProperty = null;
        string? previewColor = null;
        var window = new SettingsWindow(
            new AppConfig(),
            new RecordingConfigService(),
            new FlowKeysConfigService(temporary.File("flowkeys_config.json")),
            colorPreviewChanged: (propertyName, color) =>
            {
                previewProperty = propertyName;
                previewColor = color;
            });
        try
        {
            var viewModel = (SettingsWindowViewModel)window.DataContext;
            viewModel.KeyTextOpacityPercent = 50;

            Assert.AreEqual(nameof(SettingsWindowViewModel.KeyTextColor), previewProperty);
            Assert.AreEqual(viewModel.KeyTextColor, previewColor);
        }
        finally
        {
            window.Close();
        }
    }

    [TestMethod]
    public void ColorPickerLoadsCssRgbaValue()
    {
        var window = new ColorPickerWindow("#33669980");
        try
        {
            string? changedColor = null;
            window.SelectedColorChanged += color => changedColor = color;
            var redTextBox = (System.Windows.Controls.TextBox)window.FindName("RedTextBox");
            redTextBox.Text = "64";

            Assert.AreEqual("#40669980", window.SelectedCssColor);
            Assert.AreEqual("#40669980", changedColor);
            Assert.AreEqual(WindowStartupLocation.CenterOwner, window.WindowStartupLocation);
            Assert.IsFalse(window.ShowInTaskbar);
            Assert.IsNotNull(window.Icon);
        }
        finally
        {
            window.Close();
        }
    }

    [TestMethod]
    public void PackagedIconProvidesTrayResolution()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/FlowKeys;component/FlowF_IconPack/FlowF.ico"));

        Assert.IsNotNull(resource);
        using (resource.Stream)
        using (var icon = new System.Drawing.Icon(resource.Stream, 16, 16))
        {
            Assert.AreEqual(16, icon.Width);
            Assert.AreEqual(16, icon.Height);
        }
    }
}
