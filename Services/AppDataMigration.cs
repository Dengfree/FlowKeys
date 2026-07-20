using System.IO;

namespace FlowKeys.Services;

/// <summary>将旧版 OnScreenKeyboard 用户数据复制到 FlowKeys 配置目录。</summary>
public static class AppDataMigration
{
    public static void Migrate()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        Migrate(
            Path.Combine(appData, "OnScreenKeyboard"),
            Path.Combine(appData, "FlowKeys"));
    }

    public static void Migrate(string legacyDirectory, string currentDirectory)
    {
        try
        {
            if (!Directory.Exists(legacyDirectory))
                return;

            CopyIfMissing(
                Path.Combine(legacyDirectory, "config.json"),
                Path.Combine(currentDirectory, "config.json"));
            CopyIfMissing(
                Path.Combine(legacyDirectory, "overkeys_config.json"),
                Path.Combine(currentDirectory, "flowkeys_config.json"));
            CopyIfMissing(
                Path.Combine(legacyDirectory, "logs", "onscreenkeyboard.log"),
                Path.Combine(currentDirectory, "logs", "flowkeys.log"));
        }
        catch
        {
            // 迁移失败时继续使用 FlowKeys 默认配置，避免阻止应用启动。
        }
    }

    private static void CopyIfMissing(string sourcePath, string destinationPath)
    {
        if (!File.Exists(sourcePath) || File.Exists(destinationPath))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        File.Copy(sourcePath, destinationPath);
    }
}
