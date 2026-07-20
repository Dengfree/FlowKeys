using FlowKeys.Models;
using FlowKeys.ViewModels;

namespace FlowKeys.Tests;

[TestClass]
public sealed class MainWindowViewModelTests
{
    [TestMethod]
    public void BuiltInLayoutBuildsDynamicRowsAndOptionalTopRow()
    {
        var config = new AppConfig { ShowTopRow = false };
        var viewModel = new MainWindowViewModel(config, new RecordingKeyboardInputService());

        Assert.AreEqual(4, viewModel.KeyboardRows.Count);

        config.ShowTopRow = true;
        viewModel.ApplyPreferences(config);

        Assert.AreEqual(5, viewModel.KeyboardRows.Count);
        Assert.IsTrue(viewModel.KeyboardRows[0].Keys.Any(key => key.InputValue == "1"));
    }

    [TestMethod]
    public void KeyboardScaleUsesConfiguredProportion()
    {
        var viewModel = new MainWindowViewModel(
            new AppConfig { KeyboardScale = 1.5 },
            new RecordingKeyboardInputService());

        Assert.AreEqual(1.5, viewModel.KeyboardScale, 0.001);
    }

    [TestMethod]
    public void CssKeyboardColorsConvertToWpfArgb()
    {
        var viewModel = new MainWindowViewModel(
            new AppConfig
            {
                KeyNotPressedColor = "#33669980",
                KeyTextColor = "#11223340"
            },
            new RecordingKeyboardInputService());

        Assert.AreEqual("#80336699", viewModel.KeyNotPressedColor);
        Assert.AreEqual("#40112233", viewModel.KeyTextColor);
    }

    [TestMethod]
    public void ColorPreviewUpdatesExistingKeysWithoutRebuildingRows()
    {
        var config = new AppConfig { KeyNotPressedColor = "#10151DE6" };
        var viewModel = new MainWindowViewModel(config, new RecordingKeyboardInputService());
        KeyboardRowViewModel originalRow = viewModel.KeyboardRows[0];
        KeyboardKeyViewModel originalKey = originalRow.Keys.First(key => !key.IsSpacer);
        var changedProperties = new List<string>();
        viewModel.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is not null)
                changedProperties.Add(eventArgs.PropertyName);
        };

        viewModel.ApplyColorPreview(nameof(AppConfig.KeyNotPressedColor), "#33669980");

        Assert.IsTrue(ReferenceEquals(originalRow, viewModel.KeyboardRows[0]));
        Assert.IsTrue(ReferenceEquals(originalKey, viewModel.KeyboardRows[0].Keys.First(key => !key.IsSpacer)));
        Assert.AreEqual("#33669980", config.KeyNotPressedColor);
        Assert.AreEqual("#80336699", originalKey.NormalBackground);
        Assert.IsTrue(changedProperties.Contains(nameof(MainWindowViewModel.KeyNotPressedColor)));
    }

    [TestMethod]
    public void LearningColorPreviewUpdatesOnlyCurrentKeyBackgrounds()
    {
        var config = new AppConfig { LearningModeEnabled = true };
        var viewModel = new MainWindowViewModel(config, new RecordingKeyboardInputService());
        KeyboardKeyViewModel originalKey = FindKey(viewModel, "A");

        viewModel.ApplyColorPreview(nameof(AppConfig.PinkyLeftColor), "#FF010203");

        Assert.AreEqual("#FF010203", config.PinkyLeftColor);
        Assert.AreEqual("#FF010203", originalKey.NormalBackground);
    }

    [TestMethod]
    public void FullQwertyPresetIncludesFunctionModifiersAndBackspace()
    {
        var input = new RecordingKeyboardInputService();
        var config = new AppConfig
        {
            KeyboardLayoutName = "QWERTY Full",
            ShowTopRow = false
        };
        var viewModel = new MainWindowViewModel(config, input);

        Assert.AreEqual(6, viewModel.KeyboardRows.Count);
        Assert.IsNotNull(FindKey(viewModel, "F12"));
        Assert.IsNotNull(FindKey(viewModel, "CapsLock"));
        Assert.IsNotNull(FindKey(viewModel, "LControl"));
        Assert.IsNotNull(FindKey(viewModel, "Fn"));

        KeyboardKeyViewModel backspace = FindKey(viewModel, "Backspace");
        Assert.IsTrue(backspace.Width > FindKey(viewModel, "A").Width);
        Assert.AreEqual("Back", backspace.DisplayText);
        Assert.AreEqual("Esc", FindKey(viewModel, "Escape").DisplayText);
        Assert.AreEqual("Caps", FindKey(viewModel, "CapsLock").DisplayText);
        Assert.AreEqual("Shift", FindKey(viewModel, "LShift").DisplayText);
        Assert.AreEqual("Ctrl", FindKey(viewModel, "RControl").DisplayText);
        Assert.AreEqual("Alt", FindKey(viewModel, "RAlt").DisplayText);

        double[] rowWidths = viewModel.KeyboardRows
            .Select(row => row.Keys.Sum(key => key.Width + config.KeyPadding * 2))
            .ToArray();
        Assert.IsTrue(rowWidths.Max() - rowWidths.Min() < 0.001);
        Assert.IsTrue(viewModel.KeyboardRows.All(row =>
            row.Keys.First().LabelTextAlignment == System.Windows.TextAlignment.Left));
        Assert.IsTrue(viewModel.KeyboardRows.All(row =>
            row.Keys.Last().LabelTextAlignment == System.Windows.TextAlignment.Right));

        viewModel.KeyCommand.Execute(backspace);
        Assert.AreEqual((byte)0x08, input.SentVirtualKeys.Single());
    }

    [TestMethod]
    public void PhysicalKeyPressUpdatesMatchingDynamicKey()
    {
        var viewModel = new MainWindowViewModel(new AppConfig(), new RecordingKeyboardInputService());
        KeyboardKeyViewModel key = FindKey(viewModel, "A");

        viewModel.SetPhysicalKeyState(0x41, true);
        Assert.IsTrue(key.IsPressed);

        viewModel.SetPhysicalKeyState(0x41, false);
        Assert.IsFalse(key.IsPressed);
    }

    [TestMethod]
    public void CustomAliasRequiresAllPhysicalKeys()
    {
        var layout = new KeyboardLayout
        {
            Name = "Alias",
            Keys = [[], ["COPY"], [], [], [" "]]
        };
        var userConfig = new FlowKeysConfig
        {
            UserLayouts = [layout],
            CustomAliases = new Dictionary<string, List<string>> { ["COPY"] = ["Ctrl", "C"] }
        };
        var config = new AppConfig { KeyboardLayoutName = "Alias", UseUserLayouts = true };
        var viewModel = new MainWindowViewModel(config, new RecordingKeyboardInputService());
        viewModel.ApplyPreferences(config, userConfig);
        KeyboardKeyViewModel key = FindKey(viewModel, "COPY");

        viewModel.SetPhysicalKeyState(0xA2, true);
        Assert.IsFalse(key.IsPressed);

        viewModel.SetPhysicalKeyState(0x43, true);
        Assert.IsTrue(key.IsPressed);

        viewModel.SetPhysicalKeyState(0xA2, false);
        Assert.IsFalse(key.IsPressed);
    }

    [TestMethod]
    public void ReactiveShiftUsesCustomMapping()
    {
        var config = new AppConfig { ShowTopRow = true, ReactiveShiftEnabled = true };
        var userConfig = new FlowKeysConfig
        {
            CustomShiftMappings = new Dictionary<string, string> { ["1"] = "ONE" }
        };
        var viewModel = new MainWindowViewModel(config, new RecordingKeyboardInputService());
        viewModel.ApplyPreferences(config, userConfig);
        KeyboardKeyViewModel key = FindKey(viewModel, "1");

        viewModel.SetPhysicalKeyState(0xA0, true);

        Assert.AreEqual("ONE", key.DisplayText);
    }

    [TestMethod]
    public void ClickCommandPreservesVirtualKeyboardInput()
    {
        var input = new RecordingKeyboardInputService();
        var viewModel = new MainWindowViewModel(new AppConfig(), input);

        viewModel.KeyCommand.Execute(FindKey(viewModel, "A"));

        Assert.AreEqual(1, input.SentKeys.Count);
        Assert.AreEqual("A:False:False:False", input.SentKeys[0]);
    }

    [TestMethod]
    public void CanonicalNamesCoverLettersSymbolsAndFunctionKeys()
    {
        Assert.AreEqual("A", MainWindowViewModel.GetCanonicalKeyName(0x41));
        Assert.AreEqual("F12", MainWindowViewModel.GetCanonicalKeyName(0x7B));
        Assert.AreEqual(";", MainWindowViewModel.GetCanonicalKeyName(0xBA));
        Assert.AreEqual("Backspace", MainWindowViewModel.NormalizeKeyName("BSPC"));
    }

    private static KeyboardKeyViewModel FindKey(MainWindowViewModel viewModel, string inputValue) =>
        viewModel.KeyboardRows.SelectMany(row => row.Keys)
            .First(key => key.InputValue.Equals(inputValue, StringComparison.OrdinalIgnoreCase));
}
