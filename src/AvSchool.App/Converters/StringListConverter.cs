using System.Globalization;

namespace AvSchool.App.Converters;

public class StringListConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is List<string> { Count: > 0 } names ? string.Join(", ", names) : "Vacant";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
