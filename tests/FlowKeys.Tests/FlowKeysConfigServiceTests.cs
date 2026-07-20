using FlowKeys.Models;
using FlowKeys.Services;

namespace FlowKeys.Tests;

[TestClass]
public sealed class FlowKeysConfigServiceTests
{
    [TestMethod]
    public void MissingConfigCreatesUsableTemplate()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("flowkeys_config.json");
        var service = new FlowKeysConfigService(path);

        FlowKeysConfig config = service.Load();

        Assert.IsTrue(File.Exists(path));
        Assert.AreEqual("QWERTY", config.DefaultUserLayout);
        Assert.IsNotNull(config.UserLayouts);
    }

    [TestMethod]
    public void CommentsTrailingCommasAndCustomDataAreAccepted()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("flowkeys_config.json");
        File.WriteAllText(path, """
            {
              // FlowKeys 配置允许使用注释。
              "defaultUserLayout": "LayerOne",
              "userLayouts": [
                { "name": "LayerOne", "keys": [["A", "B"], [" "]], },
              ],
              "customShiftMappings": { "1": "!" },
              "customAliases": { "A": ["Ctrl", "A"] },
              "customKeys": { "keyCodeMap": { "A": 65 }, "keyCodeShiftMap": {} },
              "ignoredKeys": ["Escape"],
            }
            """);

        FlowKeysConfig config = new FlowKeysConfigService(path).Load();

        Assert.AreEqual("LayerOne", config.DefaultUserLayout);
        Assert.AreEqual(1, config.UserLayouts.Count);
        CollectionAssert.AreEqual(new[] { "A", "B" }, config.UserLayouts[0].Keys[0]);
        Assert.AreEqual("!", config.CustomShiftMappings["1"]);
        CollectionAssert.AreEqual(new[] { "Ctrl", "A" }, config.CustomAliases["A"]);
        Assert.AreEqual(65, config.CustomKeys.KeyCodeMap["A"]);
        CollectionAssert.Contains(config.IgnoredKeys, "Escape");
    }

    [TestMethod]
    public void ExplicitNullCollectionsAndInvalidLayoutsAreNormalized()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("flowkeys_config.json");
        File.WriteAllText(path, """
            {
              "userLayouts": [
                { "name": "", "keys": [["A"]] },
                { "name": "Valid", "keys": [null, ["B"]] }
              ],
              "customShiftMappings": null,
              "customAliases": null,
              "customKeys": null,
              "ignoredKeys": null
            }
            """);

        FlowKeysConfig config = new FlowKeysConfigService(path).Load();

        Assert.AreEqual(1, config.UserLayouts.Count);
        Assert.AreEqual("Valid", config.UserLayouts[0].Name);
        Assert.AreEqual(0, config.UserLayouts[0].Keys[0].Count);
        Assert.IsNotNull(config.CustomShiftMappings);
        Assert.IsNotNull(config.CustomAliases);
        Assert.IsNotNull(config.CustomKeys);
        Assert.IsNotNull(config.IgnoredKeys);
    }

    [TestMethod]
    public void MalformedAdvancedConfigFallsBackSafely()
    {
        using var temporary = new TemporaryDirectory();
        string path = temporary.File("flowkeys_config.json");
        File.WriteAllText(path, "not-json");

        FlowKeysConfig config = new FlowKeysConfigService(path).Load();

        Assert.AreEqual(0, config.UserLayouts.Count);
        Assert.AreEqual("127.0.0.1", config.KanataHost);
        Assert.AreEqual(4039, config.KanataPort);
    }
}
