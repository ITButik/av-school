using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class AdmissionSummaryViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;

    [ObservableProperty] private int _studentId;
    [ObservableProperty] private Student? _student;

    public string ClassSectionLabel
    {
        get
        {
            var record = Student?.AcademicRecords.FirstOrDefault();
            if (record is null) return string.Empty;
            return record.Section is null ? record.ClassGrade.Name : $"{record.ClassGrade.Name}-{record.Section.Name}";
        }
    }

    public string FeeSummary
    {
        get
        {
            if (Student is null || Student.FeeAssignments.Count == 0) return "No fees assigned.";
            return string.Join("\n", Student.FeeAssignments.Select(f => $"{f.FeeCategory.Name}: ₹{f.MonthlyAmount:N0}/month"));
        }
    }

    public AdmissionSummaryViewModel(IStudentService studentService)
    {
        _studentService = studentService;
        Title = "Admission Complete";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (StudentId == 0) return;
        Student = await _studentService.GetDetailAsync(StudentId);
        OnPropertyChanged(nameof(ClassSectionLabel));
        OnPropertyChanged(nameof(FeeSummary));
    }

    [RelayCommand]
    private async Task ShareAsync()
    {
        if (Student is null) return;

        var text =
            $"Admission Confirmation\n\n" +
            $"Student: {Student.FullName}\n" +
            $"Admission No.: {Student.AdmissionNumber}\n" +
            $"Class: {ClassSectionLabel}\n" +
            $"Admission Date: {Student.AdmissionDate:d}\n" +
            (Student.FatherName is not null ? $"Father: {Student.FatherName}\n" : string.Empty) +
            $"\nFees:\n{FeeSummary}";

        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Text = text,
            Title = "Admission Confirmation"
        });
    }

    [RelayCommand]
    private async Task DoneAsync()
    {
        await Shell.Current.GoToAsync($"//{Routes.Students}");
    }
}
