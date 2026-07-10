using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class ReportsHomeViewModel : ViewModelBase
{
    public ObservableCollection<MoreMenuItem> Reports { get; } =
    [
        new("Student List", "All students for a year, class & section", true, Routes.StudentListReport),
        new("Fee Collection", "Payments received in a date range", true, Routes.FeeCollectionReport),
        new("Pending Fees", "Outstanding dues by student", true, Routes.PendingFeesReport),
        new("Room Occupancy", "Bed occupancy by room", true, Routes.RoomOccupancyReport),
        new("Hostel Allotments", "Currently allotted students", true, Routes.HostelAllotmentsReport)
    ];

    public ReportsHomeViewModel()
    {
        Title = "Reports";
    }

    [RelayCommand]
    private async Task OpenAsync(MoreMenuItem item)
    {
        if (item.Route is not null) await Shell.Current.GoToAsync(item.Route);
    }
}
