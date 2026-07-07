using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using PriceMonitor.Presentation;

namespace PriceMonitor.Presentation.Views;

public partial class MainWindow : Window
{
    private bool _forceClose;
    private DataGridCellInfo? _rightClickedCell;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_forceClose && System.Windows.Application.Current is Presentation.App)
        {
            var settings = (DataContext as Application.ViewModels.MainViewModel)?.GetSettings();
            if (settings?.MinimizeToTray == true)
            {
                Hide();
                e.Cancel = true;
                return;
            }
        }
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            var settings = (DataContext as Application.ViewModels.MainViewModel)?.GetSettings();
            if (settings?.MinimizeToTray == true)
            {
                Hide();
            }
        }
    }

    public void ForceClose()
    {
        _forceClose = true;
        Close();
    }

    private void DataGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not DataGrid grid) return;
        var pos = Mouse.GetPosition(grid);
        var hit = grid.InputHitTest(pos) as DependencyObject;
        while (hit != null)
        {
            if (hit is DataGridCell cell)
            {
                _rightClickedCell = new DataGridCellInfo(cell);
                grid.SelectedItem = _rightClickedCell.Value.Item;
                return;
            }
            hit = VisualTreeHelper.GetParent(hit);
        }
        _rightClickedCell = null;
    }

    private void CopyCell_Click(object sender, RoutedEventArgs e)
    {
        var grid = GetContextDataGrid(sender);
        if (grid == null) return;

        var ci = _rightClickedCell ?? grid.CurrentCell;
        if (ci.Item == null || ci.Column == null) return;

        if (ci.Column is DataGridBoundColumn bound && bound.Binding is Binding b)
        {
            var prop = ci.Item.GetType().GetProperty(b.Path.Path);
            if (prop != null)
                Clipboard.SetText(prop.GetValue(ci.Item)?.ToString() ?? "");
        }
    }

    private void CopyRow_Click(object sender, RoutedEventArgs e)
    {
        var grid = GetContextDataGrid(sender);
        if (grid == null) return;

        var ci = _rightClickedCell ?? grid.CurrentCell;
        if (ci.Item == null) return;

        var item = ci.Item;
        var parts = new List<string>();
        foreach (var col in grid.Columns)
        {
            if (col is DataGridBoundColumn bound && bound.Binding is Binding b)
            {
                var prop = item.GetType().GetProperty(b.Path.Path);
                parts.Add(prop?.GetValue(item)?.ToString() ?? "");
            }
        }
        Clipboard.SetText(string.Join("\t", parts));
    }

    private static DataGrid? GetContextDataGrid(object sender)
    {
        if (sender is not MenuItem mi) return null;
        var ctx = mi.Parent as ContextMenu;
        return ctx?.PlacementTarget as DataGrid;
    }
}
