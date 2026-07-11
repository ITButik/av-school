using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class MoreViewModel : ViewModelBase
{
    public ObservableCollection<MoreMenuItem> MenuItems { get; } =
    [
        new("School Settings", "Profile, academic year, classes & sections", true, Routes.SchoolSettings),
        new("Fee Structure", "Set up fee categories and rates", true, Routes.FeeStructure),
        new("Promote Class", "Move students to a new class for a new academic year", true, Routes.ClassPromotion),
        new("Reports", "Student, fee, and hostel reports", true, Routes.ReportsHome),
        new("Backup & Restore", "Export or restore your data", true, Routes.BackupRestore),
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
