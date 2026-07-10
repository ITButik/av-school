using System.Globalization;

namespace AvSchool.App.Converters;

/// <summary>True when the bound string is non-empty — used to show/hide error banners and similar
/// conditional text without a separate boolean property per message.</summary>
public class StringToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        !string.IsNullOrWhiteSpace(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
