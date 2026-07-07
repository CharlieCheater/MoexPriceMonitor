using System.Windows;
using PriceMonitor.Application.ViewModels;

namespace PriceMonitor.Presentation.Views.Dialogs;

public partial class AlertDialogWindow : Window
{
    private readonly AlertDialogViewModel _vm;

    public AlertDialogWindow(AlertDialogViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        Title = string.IsNullOrWhiteSpace(vm.Ticker) ? "Добавить оповещение" : "Изменить оповещение";
    }

    private void Ok_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_vm.Ticker))
        {
            MessageBox.Show("Введите тикер или ISIN", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
