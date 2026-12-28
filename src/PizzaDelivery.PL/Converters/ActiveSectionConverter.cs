using System.Globalization;
using System.Windows.Data;

namespace PizzaDelivery.PL.Converters;

public sealed class ActiveSectionConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length == 2 && values[0] is string current && values[1] is string section && current == section;

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
