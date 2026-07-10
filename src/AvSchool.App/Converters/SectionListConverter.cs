using System.Globalization;
using AvSchool.Domain.Entities;

namespace AvSchool.App.Converters;

public class SectionListConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is List<Section> { Count: > 0 } sections
            ? "Sections: " + string.Join(", ", sections.Select(s => s.Name))
            : "No sections yet";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
