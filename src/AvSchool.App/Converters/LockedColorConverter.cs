using System.Globalization;

namespace AvSchool.App.Converters;

public class LockedColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#B23B2E") : Color.FromArgb("#2F7A4F");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
