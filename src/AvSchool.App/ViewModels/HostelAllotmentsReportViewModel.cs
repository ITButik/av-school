using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace AvSchool.App.ViewModels;

public partial class HostelAllotmentsReportViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IRoomService _roomService;

    public ObservableCollection<int> Floors { get; } = [];

    [ObservableProperty] private int? _selectedFloor;
    [ObservableProperty] private HostelAllotmentsReport? _report;

    public HostelAllotmentsReportViewModel(IReportService reportService, IRoomService roomService)
    {
        _reportService = reportService;
        _roomService = roomService;
        Title = "Hostel Allotments Report";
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
            Report = await _reportService.GetHostelAllotmentsReportAsync(SelectedFloor);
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
            $"{r.RoomNumber}{(r.BedNumber is int b ? $"-{b}" : string.Empty)}  {r.StudentName} ({r.AdmissionNumber})  {r.ClassSectionLabel}  since {r.AllotmentDate:d}");

        var text = $"Hostel Allotments Report\n" +
                   $"Total: {Report.TotalCount}\n\n" +
                   string.Join("\n", lines);

        await Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = "Hostel Allotments Report" });
    }
}
