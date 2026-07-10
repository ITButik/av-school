using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class StudentListViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _academicYearService;

    private int _currentYearId;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private StudentFilter _selectedFilter = StudentFilter.All;
    [ObservableProperty] private int _totalStudentCount;

    public ObservableCollection<StudentListItem> Students { get; } = [];

    public StudentListViewModel(IStudentService studentService, IAcademicYearService academicYearService)
    {
        _studentService = studentService;
        _academicYearService = academicYearService;
        Title = "Students";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        var year = await _academicYearService.GetCurrentAsync();
        if (year is null) return;
        _currentYearId = year.Id;
        await SearchAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = SearchAsync();

    [RelayCommand]
    private async Task SetFilterAsync(StudentFilter filter)
    {
        SelectedFilter = filter;
        await SearchAsync();
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (_currentYearId == 0) return;
        IsBusy = true;
        try
        {
            var results = await _studentService.SearchAsync(_currentYearId, SearchText, SelectedFilter);
            Students.Clear();
            foreach (var item in results) Students.Add(item);

            // "All" count is independent of the currently applied filter, so the pill always reflects
            // the school's total headcount for the year rather than the last-run filtered result.
            var all = await _studentService.SearchAsync(_currentYearId, null, StudentFilter.All);
            TotalStudentCount = all.Count;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenStudentAsync(StudentListItem item)
    {
        await Shell.Current.GoToAsync(Routes.StudentDetail, new Dictionary<string, object> { ["studentId"] = item.Id });
    }

    [RelayCommand]
    private async Task NewAdmissionAsync()
    {
        await Shell.Current.GoToAsync(Routes.Admission);
    }
}
