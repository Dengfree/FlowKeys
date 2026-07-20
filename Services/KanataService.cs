using System.IO;
using System.Net.Sockets;
using System.Text.Json;

namespace FlowKeys.Services;

/// <summary>维护与 Kanata TCP 服务的连接，并把层变更消息转换为应用事件。</summary>
public sealed class KanataService : IDisposable
{
    private CancellationTokenSource? cancellation;
    private Task? connectionTask;
    private string host = "127.0.0.1";
    private int port = 4039;
    private bool isConnected;

    public event Action<string>? LayerChanged;
    public event Action<bool, string>? ConnectionStateChanged;
    public event Action? Disconnected;

    // 地址变化时重建连接；相同地址重复启动不会创建第二个后台任务。
    public void Start(string kanataHost, int kanataPort)
    {
        string normalizedHost = string.IsNullOrWhiteSpace(kanataHost) ? "127.0.0.1" : kanataHost;
        int normalizedPort = Math.Clamp(kanataPort, 1, 65535);
        if (cancellation is not null && host == normalizedHost && port == normalizedPort)
            return;

        Stop();
        host = normalizedHost;
        port = normalizedPort;
        cancellation = new CancellationTokenSource();
        ConnectionStateChanged?.Invoke(false, "正在连接");
        connectionTask = RunAsync(cancellation.Token);
    }

    // 取消连接和重连循环，并重置当前连接状态。
    public void Stop()
    {
        bool wasConnected = isConnected;
        cancellation?.Cancel();
        cancellation?.Dispose();
        cancellation = null;
        connectionTask = null;
        isConnected = false;
        if (wasConnected)
            ConnectionStateChanged?.Invoke(false, "已停用");
    }

    public void Dispose() => Stop();

    // 持续读取按行分隔的 JSON；断线或连接失败后每 5 秒重试。
    private async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(host, port, token);
                isConnected = true;
                AppLogger.Info(nameof(KanataService), $"已连接到 {host}:{port}");
                ConnectionStateChanged?.Invoke(true, "已连接");
                using NetworkStream stream = client.GetStream();
                using var reader = new StreamReader(stream);

                while (!token.IsCancellationRequested)
                {
                    string? message = await reader.ReadLineAsync(token);
                    if (message is null)
                        break;
                    HandleMessage(message);
                }

                NotifyDisconnected();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                NotifyDisconnected();
                AppLogger.Warning(nameof(KanataService), $"连接失败，5 秒后重试：{exception.Message}");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    // 只在真实连接断开时触发 Disconnected，连接失败阶段仅更新状态文本。
    private void NotifyDisconnected()
    {
        if (!isConnected)
        {
            ConnectionStateChanged?.Invoke(false, "等待重连");
            return;
        }

        isConnected = false;
        AppLogger.Warning(nameof(KanataService), "连接已断开");
        ConnectionStateChanged?.Invoke(false, "等待重连");
        Disconnected?.Invoke();
    }

    private void HandleMessage(string message)
    {
        string? layerName = ParseLayerName(message);
        if (layerName is not null)
            LayerChanged?.Invoke(layerName);
    }

    // 从 Kanata 的 LayerChange 消息中提取新层名称；无关或损坏消息返回 null。
    public static string? ParseLayerName(string message)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(message);
            if (!document.RootElement.TryGetProperty("LayerChange", out JsonElement change) ||
                !change.TryGetProperty("new", out JsonElement layer))
                return null;

            string? layerName = layer.GetString()?.Trim();
            return string.IsNullOrEmpty(layerName) ? null : layerName;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}