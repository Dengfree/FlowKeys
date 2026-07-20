using Microsoft.Win32;
using System.Diagnostics;

namespace FlowKeys.Services;

/// <summary>通过当前用户注册表 Run 项控制 Windows 登录后自动启动。</summary>
public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "FlowKeys";
    private const string LegacyValueName = "OnScreenKeyboard";

    public static void MigrateLegacyRegistration()
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key.GetValue(LegacyValueName) is null)
                return;

            if (key.GetValue(ValueName) is null)
            {
                string executablePath = Environment.ProcessPath
                    ?? Process.GetCurrentProcess().MainModule?.FileName
                    ?? throw new InvalidOperationException("无法确定程序路径。");
                key.SetValue(ValueName, $"\"{executablePath}\" --startup", RegistryValueKind.String);
            }

            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
        catch (Exception exception)
        {
            AppLogger.Error(nameof(StartupService), "迁移旧开机启动设置失败", exception);
        }
    }

    // 写入时使用带引号的完整可执行文件路径，关闭时只删除本应用的值。
    public bool SetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (enabled)
            {
                string executablePath = Environment.ProcessPath
                    ?? Process.GetCurrentProcess().MainModule?.FileName
                    ?? throw new InvalidOperationException("无法确定程序路径。");
                key.SetValue(ValueName, $"\"{executablePath}\" --startup", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            AppLogger.Info(nameof(StartupService), enabled ? "已启用开机启动" : "已关闭开机启动");
            return true;
        }
        catch (Exception exception)
        {
            AppLogger.Error(nameof(StartupService), "更新开机启动失败", exception);
            return false;
        }
    }
}