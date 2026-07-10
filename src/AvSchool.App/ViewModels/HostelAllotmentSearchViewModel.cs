using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class HostelAllotmentSearchViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _academicYearService;

    private int _currentYearId;

    [ObservableProperty] private string _searchText = string.Empty;

    public ObservableCollection<StudentListItem> Students { get; } = [];

    public HostelAllotmentSearchViewModel(IStudentService studentService, IAcademicYearService academicYearService)
    {
        _studentService = studentService;
        _academicYearService = academicYearService;
        Title = "Allot Room";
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
    private async Task SearchAsync()
    {
        if (_currentYearId == 0) return;
        IsBusy = true;
        try
        {
            var results = await _studentService.SearchAsync(_currentYearId, SearchText, StudentFilter.Active);
            Students.Clear();
            foreach (var item in results) Students.Add(item);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectStudentAsync(StudentListItem item)
    {
        await Shell.Current.GoToAsync(Routes.HostelAllotment, new Dictionary<string, object> { ["studentId"] = item.Id });
    }
}
