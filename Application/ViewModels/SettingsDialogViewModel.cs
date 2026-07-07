using PriceMonitor.Domain.Models;

namespace PriceMonitor.Application.ViewModels;

public class SettingsDialogViewModel : ViewModelBase
{
    private int _checkIntervalSeconds;
    private bool _minimizeToTray;

    public int CheckIntervalSeconds { get => _checkIntervalSeconds; set => Set(ref _checkIntervalSeconds, value); }
    public bool MinimizeToTray { get => _minimizeToTray; set => Set(ref _minimizeToTray, value); }

    public SettingsDialogViewModel(AppSettings current)
    {
        _checkIntervalSeconds = current.CheckIntervalSeconds;
        _minimizeToTray = current.MinimizeToTray;
    }

    public AppSettings BuildSettings()
    {
        return new AppSettings
        {
            CheckIntervalSeconds = CheckIntervalSeconds,
            MinimizeToTray = MinimizeToTray
        };
    }
}
