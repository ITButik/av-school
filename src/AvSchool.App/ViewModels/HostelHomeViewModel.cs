using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class HostelHomeViewModel : ViewModelBase
{
    private readonly IHostelAllotmentService _hostelAllotmentService;

    [ObservableProperty] private int _totalRooms;
    [ObservableProperty] private int _occupiedBeds;
    [ObservableProperty] private int _vacantBeds;
    [ObservableProperty] private decimal _hostelFeesPending;

    public ObservableCollection<HostelAllotment> RecentAllotments { get; } = [];

    public HostelHomeViewModel(IHostelAllotmentService hostelAllotmentService)
    {
        _hostelAllotmentService = hostelAllotmentService;
        Title = "Hostel";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            var summary = await _hostelAllotmentService.GetDashboardSummaryAsync();
            TotalRooms = summary.TotalRooms;
            OccupiedBeds = summary.OccupiedBeds;
            VacantBeds = summary.VacantBeds;
            HostelFeesPending = summary.HostelFeesPending;

            var allotments = await _hostelAllotmentService.GetActiveAllotmentsAsync();
            RecentAllotments.Clear();
            foreach (var allotment in allotments.Take(10)) RecentAllotments.Add(allotment);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenRoomsAsync() => await Shell.Current.GoToAsync(Routes.RoomList);

    [RelayCommand]
    private async Task AllotRoomAsync() => await Shell.Current.GoToAsync(Routes.HostelAllotmentSearch);
}
