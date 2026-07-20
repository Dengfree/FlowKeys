using System.Windows.Input;
using FlowKeys.Models;
using FlowKeys.Services;
using FlowKeys.ViewModels;

namespace FlowKeys.Tests;

[TestClass]
public sealed class SettingsWindowViewModelTests
{
    [TestMethod]
    public void ClickThroughAndAutoHideRemainMutuallyExclusive()
    {
        using var temporary = new TemporaryDirectory();
        var config = new AppConfig { AutoHideEnabled = true, ClickThrough = false };
        var viewModel = Create(config, temporary, new RecordingConfigService());

        viewModel.ClickThrough = true;
        Assert.IsTrue(viewModel.ClickThrough);
        Assert.IsFalse(viewModel.AutoHideEnabled);
        Assert.IsFalse(viewModel.CanEnableAutoHide);

        viewModel.ClickThrough = false;
        viewModel.AutoHideEnabled = true;
        Assert.IsTrue(viewModel.AutoHideEnabled);
        Assert.IsFalse(viewModel.ClickThrough);

        viewModel.ClickThrough = true;
        Assert.IsTrue(viewModel.ClickThrough);
        Assert.IsFalse(viewModel.AutoHideEnabled);
    }

    [TestMethod]
    public void DuplicateEnabledHotkeysAreRejected()
    {
        using var temporary = new TemporaryDirectory();
        var storage = new RecordingConfigService();
        var viewModel = Create(new AppConfig(), temporary, storage);
        HotkeyBindingViewModel first = viewModel.AdditionalHotkeys[0];
        HotkeyBindingViewModel second = viewModel.AdditionalHotkeys[1];
        second.Enabled = true;
        second.Ctrl = first.Ctrl;
        second.Shift = first.Shift;
        second.Alt = first.Alt;
        second.Win = first.Win;
        second.SelectedKey = first.SelectedKey;

        viewModel.SaveCommand.Execute(null);

        Assert.IsTrue(storage.SavedConfig is null);
        Assert.AreEqual("全局快捷键不能使用重复组合", viewModel.ValidationMessage);
    }

    [TestMethod]
    public void EnabledHotkeyWithoutModifierIsRejected()
    {
        using var temporary = new TemporaryDirectory();
        var storage = new RecordingConfigService();
        var viewModel = Create(new AppConfig(), temporary, storage);
        viewModel.Ctrl = false;
        viewModel.Shift = false;
        viewModel.Alt = false;
        viewModel.Win = false;

        viewModel.SaveCommand.Execute(null);

        Assert.IsTrue(storage.SavedConfig is null);
        Assert.AreEqual("请至少选择一个修饰键", viewModel.ValidationMessage);
    }

    [TestMethod]
    public void SaveClampsBoundaryValuesAndPersistsExclusiveModes()
    {
        using var temporary = new TemporaryDirectory();
        var config = new AppConfig();
        var storage = new RecordingConfigService();
        var viewModel = Create(config, temporary, storage);
        viewModel.HotkeysEnabled = false;
        viewModel.ClickThrough = true;
        viewModel.AutoHideDelaySeconds = 100;
        viewModel.WindowOpacityPercent = 2;
        viewModel.KeyboardScalePercent = 500;
        viewModel.KeyNotPressedColor = "#336699FF";
        viewModel.KeyNotPressedOpacityPercent = 50;
        viewModel.KeyTextColor = "#112233FF";
        viewModel.KeyTextOpacityPercent = 25;
        viewModel.KeySize = 500;
        viewModel.KeyPadding = -5;
        viewModel.AnimationDuration = 5;

        viewModel.SaveCommand.Execute(null);

        Assert.IsNotNull(storage.SavedConfig);
        Assert.IsTrue(config.ClickThrough);
        Assert.IsFalse(config.AutoHideEnabled);
        Assert.AreEqual(30d, config.AutoHideDelaySeconds);
        Assert.AreEqual(0.1, config.WindowOpacity, 0.001);
        Assert.AreEqual(2.0, config.KeyboardScale, 0.001);
        Assert.AreEqual("#33669980", config.KeyNotPressedColor);
        Assert.AreEqual("#11223340", config.KeyTextColor);
        Assert.AreEqual(80d, config.KeySize);
        Assert.AreEqual(0d, config.KeyPadding);
        Assert.AreEqual(50d, config.AnimationDuration);
    }

    [TestMethod]
    public void ColorChangeRaisesImmediateKeyboardPreview()
    {
        using var temporary = new TemporaryDirectory();
        var viewModel = Create(new AppConfig(), temporary, new RecordingConfigService());
        string? previewColor = null;
        viewModel.PreviewChanged += settings => previewColor = settings.KeyNotPressedColor;

        viewModel.KeyNotPressedColor = "#33669980";

        Assert.AreEqual("#33669980", previewColor);
    }

    [TestMethod]
    public void ColorOpacityUsesLightweightPreviewWithoutFullRefresh()
    {
        using var temporary = new TemporaryDirectory();
        var viewModel = Create(new AppConfig(), temporary, new RecordingConfigService());
        int fullPreviewCount = 0;
        string? previewProperty = null;
        string? previewColor = null;
        viewModel.PreviewChanged += _ => fullPreviewCount++;
        viewModel.ColorPreviewChanged += (propertyName, color) =>
        {
            previewProperty = propertyName;
            previewColor = color;
        };

        viewModel.KeyNotPressedOpacityPercent = 50;

        Assert.AreEqual(0, fullPreviewCount);
        Assert.AreEqual(nameof(SettingsWindowViewModel.KeyNotPressedColor), previewProperty);
        Assert.AreEqual(viewModel.KeyNotPressedColor, previewColor);
        Assert.IsTrue(previewColor!.EndsWith("80", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ResetLearningColorsRaisesOneFullPreview()
    {
        using var temporary = new TemporaryDirectory();
        var viewModel = Create(new AppConfig(), temporary, new RecordingConfigService());
        int fullPreviewCount = 0;
        viewModel.PreviewChanged += _ => fullPreviewCount++;

        viewModel.ResetLearningColorsCommand.Execute(null);

        Assert.AreEqual(1, fullPreviewCount);
        Assert.AreEqual("#FFED3345", viewModel.PinkyLeftColor);
        Assert.AreEqual("#FFBDE0BF", viewModel.PinkyRightColor);
    }

    [TestMethod]
    public void HotkeyDisplayStringIncludesModifiersAndDigitName()
    {
        var hotkey = new HotkeyConfig { Ctrl = true, Shift = false, Alt = true, Win = false, Key = Key.D7 };

        Assert.AreEqual("Ctrl + Alt + 7", hotkey.GetDisplayString());
    }

    private static SettingsWindowViewModel Create(
        AppConfig config,
        TemporaryDirectory temporary,
        IConfigService storage) => new(
            config,
            storage,
            new FlowKeysConfigService(temporary.File("flowkeys_config.json")));
}
