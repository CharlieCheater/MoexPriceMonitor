using PriceMonitor.Application.ViewModels;

namespace PriceMonitor.Application.Interfaces;

public interface IDialogService
{
    bool ShowAlertDialog(AlertDialogViewModel vm);
    bool ShowSettingsDialog(SettingsDialogViewModel vm);
}
