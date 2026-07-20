using FlowKeys.Models;
using FlowKeys.Services;

namespace FlowKeys.Tests;

[TestClass]
public sealed class LayerAndKanataTests
{
    [TestMethod]
    public void HeldLayersNestAndRestorePreviousLayer()
    {
        var tracker = new LayerStateTracker();
        var first = Layer("First", "held");
        var second = Layer("Second", "held");

        Assert.IsTrue(tracker.Process(first, "F1", true));
        Assert.AreEqual("First", tracker.ActiveLayer?.Name);
        Assert.IsTrue(tracker.Process(second, "F2", true));
        Assert.AreEqual("Second", tracker.ActiveLayer?.Name);
        Assert.IsTrue(tracker.Process(second, "F2", false));
        Assert.AreEqual("First", tracker.ActiveLayer?.Name);
        Assert.IsTrue(tracker.Process(first, "F1", false));
        Assert.IsTrue(tracker.ActiveLayer is null);
    }

    [TestMethod]
    public void ToggleLayerPersistsAndSecondPressDisablesIt()
    {
        var tracker = new LayerStateTracker();
        var layer = Layer("Navigation", "toggle");

        Assert.IsTrue(tracker.Process(layer, "CapsLock", true));
        Assert.AreEqual("Navigation", tracker.ActiveLayer?.Name);
        Assert.IsFalse(tracker.Process(layer, "CapsLock", false));
        Assert.AreEqual("Navigation", tracker.ActiveLayer?.Name);
        Assert.IsTrue(tracker.Process(layer, "CapsLock", true));
        Assert.IsTrue(tracker.ActiveLayer is null);
    }

    [TestMethod]
    public void HeldLayerTemporarilyOverridesToggleLayer()
    {
        var tracker = new LayerStateTracker();
        var toggled = Layer("Symbols", "toggle");
        var held = Layer("Numbers", "held");

        tracker.Process(toggled, "CapsLock", true);
        tracker.Process(held, "Space", true);
        Assert.AreEqual("Numbers", tracker.ActiveLayer?.Name);

        tracker.Process(held, "Space", false);
        Assert.AreEqual("Symbols", tracker.ActiveLayer?.Name);
    }

    [TestMethod]
    public void ResetClearsAllLayerState()
    {
        var tracker = new LayerStateTracker();
        tracker.Process(Layer("Symbols", "toggle"), "CapsLock", true);
        tracker.Process(Layer("Numbers", "held"), "Space", true);

        tracker.Reset();

        Assert.IsTrue(tracker.ActiveLayer is null);
    }

    [TestMethod]
    public void KanataLayerMessageIsParsedAndTrimmed()
    {
        string? layer = KanataService.ParseLayerName("{\"LayerChange\":{\"new\":\"  nav  \"}}");

        Assert.AreEqual("nav", layer);
    }

    [TestMethod]
    public void KanataIgnoresMalformedAndUnrelatedMessages()
    {
        Assert.IsTrue(KanataService.ParseLayerName("not-json") is null);
        Assert.IsTrue(KanataService.ParseLayerName("{\"LayerChange\":{\"old\":\"base\"}}") is null);
        Assert.IsTrue(KanataService.ParseLayerName("{\"Other\":true}") is null);
    }

    private static KeyboardLayout Layer(string name, string type) => new() { Name = name, Type = type };
}
