using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace AvSchool.App.ViewModels;

public partial class RoomOccupancyReportViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IRoomService _roomService;

    public ObservableCollection<int> Floors { get; } = [];

    [ObservableProperty] private int? _selectedFloor;
    [ObservableProperty] private RoomOccupancyReport? _report;

    public RoomOccupancyReportViewModel(IReportService reportService, IRoomService roomService)
    {
        _reportService = reportService;
        _roomService = roomService;
        Title = "Room Occupancy Report";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            var rooms = await _roomService.GetRoomsAsync();
            Floors.Clear();
            foreach (var floor in rooms.Select(r => r.Room.Floor).Distinct().OrderBy(f => f)) Floors.Add(floor);
            await RunAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SetFloorFilter(int? floor)
    {
        SelectedFloor = floor;
        _ = RunAsync();
    }

    [RelayCommand]
    private async Task RunAsync()
    {
        IsBusy = true;
        try
        {
            Report = await _reportService.GetRoomOccupancyReportAsync(SelectedFloor);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShareAsync()
    {
        if (Report is null) return;

        var lines = Report.Rows.Select(r =>
            $"{r.RoomNumber} (Floor {r.Floor}): {r.Occupied}/{r.Capacity} occupied" +
            (r.OccupantNames.Count > 0 ? $" — {string.Join(", ", r.OccupantNames)}" : string.Empty));

        var text = $"Room Occupancy Report\n" +
                   $"Total capacity: {Report.TotalCapacity}   Total occupied: {Report.TotalOccupied}\n\n" +
                   string.Join("\n", lines);

        await Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = "Room Occupancy Report" });
    }
}
