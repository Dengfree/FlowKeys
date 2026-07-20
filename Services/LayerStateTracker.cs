using FlowKeys.Models;

namespace FlowKeys.Services;

/// <summary>维护用户布局的 Held 和 Toggle 层状态，不依赖具体界面。</summary>
public sealed class LayerStateTracker
{
    private readonly List<(string Trigger, KeyboardLayout Layout)> heldLayers = [];
    private KeyboardLayout? toggledLayer;

    // 后按下的 Held 层优先，其次使用持续生效的 Toggle 层。
    public KeyboardLayout? ActiveLayer => heldLayers.LastOrDefault().Layout ?? toggledLayer;

    // 处理层触发键状态；返回 true 表示活动层可能发生变化。
    public bool Process(KeyboardLayout layer, string keyName, bool isKeyDown)
    {
        if (layer.Type?.Equals("held", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (isKeyDown && heldLayers.All(item =>
                    !item.Trigger.Equals(keyName, StringComparison.OrdinalIgnoreCase)))
            {
                heldLayers.Add((keyName, layer));
                return true;
            }

            if (!isKeyDown)
                return heldLayers.RemoveAll(item =>
                    item.Trigger.Equals(keyName, StringComparison.OrdinalIgnoreCase)) > 0;

            return false;
        }

        if (!isKeyDown || layer.Type?.Equals("toggle", StringComparison.OrdinalIgnoreCase) != true)
            return false;

        toggledLayer = toggledLayer?.Name.Equals(layer.Name, StringComparison.OrdinalIgnoreCase) == true
            ? null
            : layer;
        return true;
    }

    // 配置重载时清除全部旧层，避免引用已经删除的布局。
    public void Reset()
    {
        heldLayers.Clear();
        toggledLayer = null;
    }
}
