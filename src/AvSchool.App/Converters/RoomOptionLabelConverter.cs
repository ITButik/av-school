using System.Globalization;
using AvSchool.Domain.Abstractions;

namespace AvSchool.App.Converters;

public class RoomOptionLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is RoomWithOccupancy r
            ? $"{r.Room.RoomNumber} · Floor {r.Room.Floor} ({r.OccupiedBeds}/{r.Room.BedCapacity})"
            : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
