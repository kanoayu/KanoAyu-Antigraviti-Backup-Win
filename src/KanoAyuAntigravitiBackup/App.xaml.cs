using System;
using System.Linq;
using System.Threading;
using System.Windows;
using KanoAyuAntigravitiBackup.Services;

namespace KanoAyuAntigravitiBackup;

public partial class App : Application
{
    private static Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        const string mutexName = "Global\\KanoAyuAntigravitiBackup_SingleInstanceMutex";
        _mutex = new Mutex(true, mutexName, out bool createdNew);

        if (!createdNew)
        {
            MessageBox.Show("KanoAyu Antigravity Backup は既に実行中です。\nタスクトレイのアイコンをご確認ください。", "起動確認", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        bool isPersonalArg = e.Args.Any(arg => arg.Equals("--personal", StringComparison.OrdinalIgnoreCase));
        if (isPersonalArg)
        {
            TemplateService.EnablePersonalEditionRuntime();
        }

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;

        bool startMinimized = e.Args.Any(arg => arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        if (startMinimized)
        {
            mainWindow.WindowState = WindowState.Minimized;
            mainWindow.Hide();
        }
        else
        {
            mainWindow.Show();
            mainWindow.Activate();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
