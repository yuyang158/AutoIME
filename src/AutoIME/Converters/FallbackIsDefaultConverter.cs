using System.Globalization;
using System.Windows.Data;
using AutoIME.Models;

namespace AutoIME.Converters;

public sealed class FallbackIsDefaultConverter : IValueConverter
{
    public static FallbackIsDefaultConverter Instance { get; } = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is FallbackMode.UseDefaultIme;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
