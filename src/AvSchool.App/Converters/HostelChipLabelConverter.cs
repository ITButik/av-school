using System.Globalization;

namespace AvSchool.App.Converters;

public class HostelChipLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? "HOSTELLER" : "DAY SCHOLAR";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
