using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class MoreViewModel : ViewModelBase
{
    public ObservableCollection<MoreMenuItem> MenuItems { get; } =
    [
        new("School Settings", "Profile, academic year, classes & sections", true, Routes.SchoolSettings),
        new("Fee Structure", "Set up fee categories and rates", false, null),
        new("Reports", "Student, fee, and hostel reports", false, null),
        new("Backup & Restore", "Export or restore your data", false, null),
        new("Users & Roles", "Manage staff accounts", false, null),
        new("Activity Log", "Recent significant actions", false, null)
    ];

    public MoreViewModel()
    {
        Title = "More";
    }

    [RelayCommand]
    private async Task OpenAsync(MoreMenuItem item)
    {
        if (!item.IsEnabled || item.Route is null) return;
        await Shell.Current.GoToAsync(item.Route);
    }
}
