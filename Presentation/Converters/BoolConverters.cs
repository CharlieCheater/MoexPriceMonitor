using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PriceMonitor.Presentation.Converters;

[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => (bool)v ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => (Visibility)v == Visibility.Visible;
}

[ValueConversion(typeof(bool), typeof(double))]
public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => (bool)v ? 1.0 : 0.3;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => (double)v > 0.5;
}

[ValueConversion(typeof(bool), typeof(bool))]
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => !(bool)v;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => !(bool)v;
}
