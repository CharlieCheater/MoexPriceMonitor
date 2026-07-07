using System.Windows;
using PriceMonitor.Application.Interfaces;
using PriceMonitor.Application.ViewModels;
using PriceMonitor.Infrastructure.Persistence;
using PriceMonitor.Infrastructure.Services;
using PriceMonitor.Presentation.Views;

namespace PriceMonitor.Presentation;

public partial class App : System.Windows.Application, INotifyIconHost, IDialogService
{
    private TrayService? _tray;
    private MainViewModel? _mainVm;

    protected override void OnStartup(StartupEventArgs e)
    {
        var moex = new MoexService();
        var dataStore = new JsonDataStore();

        _mainVm = new MainViewModel(moex, dataStore, this, this);
        _tray = new TrayService(this);
        _tray.SetShowAction(() =>
        {
            if (MainWindow == null) return;
            MainWindow.Show();
            MainWindow.Activate();
            MainWindow.WindowState = WindowState.Normal;
        });

        var mainWindow = new MainWindow { DataContext = _mainVm };
        MainWindow = mainWindow;
        mainWindow.Show();

        _mainVm.StartTimer();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainVm?.Shutdown();
        _tray?.Dispose();
    }

    void INotifyIconHost.ShowNotification(string title, string text)
    {
        _tray?.ShowNotification(title, text);
    }

    void INotifyIconHost.CloseApp()
    {
        Shutdown();
    }

    bool IDialogService.ShowAlertDialog(AlertDialogViewModel vm)
    {
        var dlg = new Views.Dialogs.AlertDialogWindow(vm)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        return dlg.ShowDialog() == true;
    }

    bool IDialogService.ShowSettingsDialog(SettingsDialogViewModel vm)
    {
        var dlg = new Views.Dialogs.SettingsDialogWindow(vm)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        return dlg.ShowDialog() == true;
    }
}
