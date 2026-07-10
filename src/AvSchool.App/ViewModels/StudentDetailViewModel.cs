using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class StudentDetailViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IClock _clock;

    [ObservableProperty] private int _studentId;
    [ObservableProperty] private Student? _student;

    public string ClassSectionLabel
    {
        get
        {
            var record = Student?.AcademicRecords.OrderByDescending(r => r.AcademicYearId).FirstOrDefault();
            if (record is null) return string.Empty;
            return record.Section is null ? record.ClassGrade.Name : $"{record.ClassGrade.Name}-{record.Section.Name}";
        }
    }

    public string HostelAllotmentLabel
    {
        get
        {
            var active = Student?.HostelAllotments.FirstOrDefault(a => a.VacateDate is null);
            return active is null ? "Not currently allotted" : $"Room {active.Room.RoomNumber}" + (active.BedNumber is not null ? $" · Bed {active.BedNumber}" : string.Empty);
        }
    }

    public StudentDetailViewModel(IStudentService studentService, IClock clock)
    {
        _studentService = studentService;
        _clock = clock;
        Title = "Student Profile";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (StudentId == 0) return;
        IsBusy = true;
        try
        {
            Student = await _studentService.GetDetailAsync(StudentId);
            OnPropertyChanged(nameof(ClassSectionLabel));
            OnPropertyChanged(nameof(HostelAllotmentLabel));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        await Shell.Current.GoToAsync(Routes.StudentEdit, new Dictionary<string, object> { ["studentId"] = StudentId });
    }

    [RelayCommand]
    private async Task CollectFeeAsync()
    {
        await Shell.Current.GoToAsync(Routes.FeeCollection, new Dictionary<string, object> { ["studentId"] = StudentId });
    }

    [RelayCommand]
    private async Task ManageHostelAsync()
    {
        await Shell.Current.GoToAsync(Routes.HostelAllotment, new Dictionary<string, object> { ["studentId"] = StudentId });
    }

    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (Student is null) return;
        IsBusy = true;
        try
        {
            if (Student.IsActive)
                await _studentService.DeactivateAsync(StudentId);
            else
                await _studentService.ReactivateAsync(StudentId);

            await InitializeAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task IssueTcAsync()
    {
        if (Student is null) return;
        var confirmed = await Shell.Current.DisplayAlert(
            "Issue Transfer Certificate",
            $"This will issue a TC to {Student.FullName} and deactivate them. This cannot be undone. Continue?",
            "Issue TC", "Cancel");
        if (!confirmed) return;

        IsBusy = true;
        try
        {
            await _studentService.IssueTcAsync(StudentId, _clock.Today);
            await InitializeAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
