using System.Windows;
using PriceMonitor.Application.ViewModels;

namespace PriceMonitor.Presentation.Views.Dialogs;

public partial class SettingsDialogWindow : Window
{
    private readonly SettingsDialogViewModel _vm;

    public SettingsDialogWindow(SettingsDialogViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
    }

    private void Ok_Click(object? sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
