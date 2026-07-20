using System.Text.Json;
using FlowKeys.Infrastructure;
using FlowKeys.Models;
using FlowKeys.Services;

namespace FlowKeys.Tests;

[TestClass]
public sealed class ConfigServiceTests
{
    [TestMethod]
    public void MissingConfigUsesSafeDefaults()
    {
        using var temporary = new TemporaryDirectory();
        var service = new ConfigService(temporary.File("config.json"));

        AppConfig config = service.Load();

        Assert.IsTrue(config.HotkeysEnabled);
        Assert.IsTrue(config.RememberWindowPosition);
        Assert.AreEqual("QWERTY", config.KeyboardLayoutName);
        Assert.AreEqual(0.85, config.WindowOpacity, 0.001);
    }

    [TestMethod]
    public void SaveAndLoadRoundTripsRepresentativeSettings()
    {
        using var temporary = new TemporaryDirectory();
        var service = new ConfigService(temporary.File("config.json"));
        var expected = new AppConfig
        {
            ClickThrough = true,
            AutoHideEnabled = false,
            KeyboardLayoutName = "Colemak",
            KeymapStyle = "Split Matrix",
            WindowOpacity = 0.65,
            ShowTopRow = true,
            HotkeysEnabled = false
        };

        service.Save(expected);
        AppConfig actual = service.Load();

        Assert.IsTrue(actual.ClickThrough);
        Assert.IsFalse(actual.AutoHideEnabled);
        Assert.AreEqual("Colemak", actual.KeyboardLayoutName);
        Assert.AreEqual("Split Matrix", actual.KeymapStyle);
        Assert.AreEqual(0.65, actual.WindowOpacity, 0.001);
        Assert.IsTrue(actual.ShowTopRow);
        Assert.IsFalse(actual.HotkeysEnabled);
    }

    [TestMethod]
    public void MalformedJsonFallsBackToDefaults()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("config.json");
        File.WriteAllText(path, "{ invalid json");

        AppConfig config = new ConfigService(path).Load();

        Assert.AreEqual("QWERTY", config.KeyboardLayoutName);
        Assert.IsNotNull(config.Hotkey);
    }

    [TestMethod]
    public void ExplicitNullHotkeysAreNormalized()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("config.json");
        File.WriteAllText(path, """
            {
              "Hotkey": null,
              "AutoHideHotkey": null,
              "ClickThroughHotkey": null,
              "TopRowHotkey": null,
              "SettingsHotkey": null,
              "IncreaseOpacityHotkey": null,
              "DecreaseOpacityHotkey": null
            }
            """);

        AppConfig config = new ConfigService(path).Load();

        Assert.IsNotNull(config.Hotkey);
        Assert.IsNotNull(config.AutoHideHotkey);
        Assert.IsNotNull(config.ClickThroughHotkey);
        Assert.IsNotNull(config.TopRowHotkey);
        Assert.IsNotNull(config.SettingsHotkey);
        Assert.IsNotNull(config.IncreaseOpacityHotkey);
        Assert.IsNotNull(config.DecreaseOpacityHotkey);
    }

    [TestMethod]
    public void LegacyWpfColorsMigrateToCssWithoutVisualChange()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("config.json");
        File.WriteAllText(path, """
            {
              "KeyNotPressedColor": "#E610151D",
              "TextPressedColor": "#FF10151D",
              "TextNotPressedColor": "#FFFAFBFE"
            }
            """);

        AppConfig config = new ConfigService(path).Load();

        Assert.AreEqual("#10151DE6", config.KeyNotPressedColor);
        Assert.AreEqual("#FAFBFEFF", config.KeyTextColor);
        Assert.AreEqual("#E610151D", CssColor.ToWpf(config.KeyNotPressedColor, CssColor.DefaultKeyBackground));
        Assert.AreEqual("#FFFAFBFE", CssColor.ToWpf(config.KeyTextColor, CssColor.DefaultKeyText));
        Assert.AreEqual(1, config.ColorFormatVersion);
    }

    [TestMethod]
    public void CssColorsNormalizeAndRoundTrip()
    {
        using var temporary = new TemporaryDirectory();
        var service = new ConfigService(temporary.File("config.json"));
        var config = new AppConfig
        {
            KeyNotPressedColor = "#3698",
            KeyTextColor = "#abc"
        };

        service.Save(config);
        AppConfig restored = service.Load();

        Assert.AreEqual("#33669988", restored.KeyNotPressedColor);
        Assert.AreEqual("#AABBCCFF", restored.KeyTextColor);
    }

    [TestMethod]
    public void InvalidCssColorsUseSafeDefaults()
    {
        using var temporary = new TemporaryDirectory();
        var service = new ConfigService(temporary.File("config.json"));
        var config = new AppConfig
        {
            KeyNotPressedColor = "invalid",
            KeyTextColor = "#12"
        };

        service.Save(config);

        Assert.AreEqual(CssColor.DefaultKeyBackground, config.KeyNotPressedColor);
        Assert.AreEqual(CssColor.DefaultKeyText, config.KeyTextColor);
    }

    [TestMethod]
    public void AppConfigIsJsonSerializable()
    {
        var config = new AppConfig { KeyboardLayoutName = "Dvorak", AnimationStyle = "Grow" };

        string json = JsonSerializer.Serialize(config);
        AppConfig? restored = JsonSerializer.Deserialize<AppConfig>(json);

        Assert.IsNotNull(restored);
        Assert.AreEqual("Dvorak", restored!.KeyboardLayoutName);
        Assert.AreEqual("Grow", restored.AnimationStyle);
    }

    [TestMethod]
    public void LegacyApplicationDataMigratesWithoutOverwritingCurrentFiles()
    {
        using var temporary = new TemporaryDirectory();
        string legacyDirectory = temporary.File("OnScreenKeyboard");
        string currentDirectory = temporary.File("FlowKeys");
        Directory.CreateDirectory(Path.Combine(legacyDirectory, "logs"));
        Directory.CreateDirectory(currentDirectory);
        File.WriteAllText(Path.Combine(legacyDirectory, "config.json"), "legacy-config");
        File.WriteAllText(Path.Combine(legacyDirectory, "overkeys_config.json"), "legacy-advanced");
        File.WriteAllText(Path.Combine(legacyDirectory, "logs", "onscreenkeyboard.log"), "legacy-log");
        File.WriteAllText(Path.Combine(currentDirectory, "config.json"), "current-config");

        AppDataMigration.Migrate(legacyDirectory, currentDirectory);

        Assert.AreEqual("current-config", File.ReadAllText(Path.Combine(currentDirectory, "config.json")));
        Assert.AreEqual("legacy-advanced", File.ReadAllText(Path.Combine(currentDirectory, "flowkeys_config.json")));
        Assert.AreEqual("legacy-log", File.ReadAllText(Path.Combine(currentDirectory, "logs", "flowkeys.log")));
    }
}
