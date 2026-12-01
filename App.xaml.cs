using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using MiniGameHub.Services;

namespace MiniGameHub;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => a.Equals("--mcp", StringComparison.OrdinalIgnoreCase)))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            McpServerService.RunAsync().GetAwaiter().GetResult();
            Shutdown(0);
            return;
        }

        DispatcherUnhandledException += App_DispatcherUnhandledException;
        McpServerService.EnsureMcpConfigExample();

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Đã xảy ra lỗi không mong muốn:\n{e.Exception.Message}",
            "Thông báo lỗi",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }
}
