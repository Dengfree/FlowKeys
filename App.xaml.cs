using System.Windows;
using System.Threading;
using FlowKeys.Services;
using WPFApp = System.Windows.Application;

namespace FlowKeys;

/// <summary>应用入口，负责单实例检查、主窗口创建和退出清理。</summary>
public partial class App : WPFApp
{
    private static readonly string MutexName = "FlowKeys_SingleInstance_Mutex";
    private Mutex? _singleInstanceMutex;
    private bool ownsSingleInstanceMutex;
    private MainWindow? mainWindow;

    // 使用命名互斥量阻止同时运行多个实例，避免热键和托盘图标冲突。
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        AppDataMigration.Migrate();
        StartupService.MigrateLegacyRegistration();
        DispatcherUnhandledException += (_, args) =>
            AppLogger.Error(nameof(App), "发生未处理的界面异常", args.Exception);
        AppLogger.Info(nameof(App), "应用正在启动");
        // 检查是否已有实例运行
        _singleInstanceMutex = new Mutex(true, MutexName, out ownsSingleInstanceMutex);

        if (!ownsSingleInstanceMutex)
        {
            // 已有实例运行，退出当前实例
            System.Windows.MessageBox.Show("FlowKeys 已在运行中！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        mainWindow = new MainWindow();
        mainWindow.Show();
    }

    // 退出时显式清理主窗口资源并释放单实例互斥量。
    private void Application_Exit(object sender, ExitEventArgs e)
    {
        AppLogger.Info(nameof(App), "应用正在退出");
        mainWindow?.Cleanup();
        if (ownsSingleInstanceMutex)
            _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
    }
}
