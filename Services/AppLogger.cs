using System.Diagnostics;
using System.IO;

namespace FlowKeys.Services;

/// <summary>线程安全的轻量日志器，同时维护最近 500 条内存日志和磁盘日志。</summary>
public static class AppLogger
{
    private static readonly object SyncRoot = new();
    private static readonly Queue<string> Entries = new();
    private const int MaximumEntries = 500;

    public static string LogPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FlowKeys",
        "logs",
        "flowkeys.log");

    static AppLogger()
    {
        try
        {
            if (!File.Exists(LogPath))
                return;
            foreach (string line in File.ReadLines(LogPath).TakeLast(MaximumEntries))
                Entries.Enqueue(line);
        }
        catch
        {
        }
    }

    public static void Info(string source, string message) => Write("INFO", source, message);
    public static void Warning(string source, string message) => Write("WARN", source, message);
    public static void Error(string source, string message, Exception? exception = null) =>
        Write("ERROR", source, exception is null ? message : $"{message}: {exception.Message}");

    public static string GetText()
    {
        lock (SyncRoot)
            return string.Join(Environment.NewLine, Entries);
    }

    public static void OpenLogFile()
    {
        EnsureLogFile();
        Process.Start(new ProcessStartInfo(LogPath) { UseShellExecute = true });
    }

    // 写入失败不会反向影响键盘主流程，日志属于辅助诊断能力。
    private static void Write(string level, string source, string message)
    {
        string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] [{source}] {message}";
        lock (SyncRoot)
        {
            Entries.Enqueue(entry);
            while (Entries.Count > MaximumEntries)
                Entries.Dequeue();

            try
            {
                EnsureLogFile();
                File.AppendAllText(LogPath, entry + Environment.NewLine);
            }
            catch
            {
            }
        }
    }

    private static void EnsureLogFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        if (!File.Exists(LogPath))
            File.WriteAllText(LogPath, string.Empty);
    }
}
