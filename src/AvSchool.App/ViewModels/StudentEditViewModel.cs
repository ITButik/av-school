using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class StudentEditViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IClassSectionService _classSectionService;

    public static IEnumerable<Gender> AllGenders => Enum.GetValues<Gender>();
    public static IEnumerable<StudentCategory> AllCategories => Enum.GetValues<StudentCategory>();

    [ObservableProperty] private int _studentId;
    private int _yearId;

    [ObservableProperty] private string _firstName = string.Empty;
    [ObservableProperty] private string _lastName = string.Empty;
    [ObservableProperty] private DateTime _dateOfBirth = DateTime.Today.AddYears(-10);
    [ObservableProperty] private Gender? _gender;
    [ObservableProperty] private string _bloodGroup = string.Empty;
    [ObservableProperty] private string _religion = string.Empty;
    [ObservableProperty] private StudentCategory? _category;
    [ObservableProperty] private string _governmentIdNumber = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _previousSchoolAttended = string.Empty;

    [ObservableProperty] private string _fatherName = string.Empty;
    [ObservableProperty] private string _fatherPhone = string.Empty;
    [ObservableProperty] private string _fatherOccupation = string.Empty;
    [ObservableProperty] private string _motherName = string.Empty;
    [ObservableProperty] private string _motherPhone = string.Empty;
    [ObservableProperty] private string _emergencyContactPhone = string.Empty;
    [ObservableProperty] private string _addressLine = string.Empty;
    [ObservableProperty] private string _city = string.Empty;
    [ObservableProperty] private string _state = string.Empty;
    [ObservableProperty] private string _pinCode = string.Empty;

    public ObservableCollection<ClassGrade> Classes { get; } = [];
    public ObservableCollection<Section> Sections { get; } = [];
    [ObservableProperty] private ClassGrade? _selectedClass;
    [ObservableProperty] private Section? _selectedSection;
    [ObservableProperty] private string _rollNumber = string.Empty;

    [ObservableProperty] private bool _isHostelResident;

    public StudentEditViewModel(IStudentService studentService, IClassSectionService classSectionService)
    {
        _studentService = studentService;
        _classSectionService = classSectionService;
        Title = "Edit Student";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (StudentId == 0) return;
        IsBusy = true;
        try
        {
            var student = await _studentService.GetDetailAsync(StudentId);
            if (student is null) return;

            FirstName = student.FirstName;
            LastName = student.LastName;
            if (student.DateOfBirth is { } dob) DateOfBirth = dob.ToDateTime(TimeOnly.MinValue);
            Gender = student.Gender;
            BloodGroup = student.BloodGroup ?? string.Empty;
            Religion = student.Religion ?? string.Empty;
            Category = student.Category;
            GovernmentIdNumber = student.GovernmentIdNumber ?? string.Empty;
            Phone = student.Phone ?? string.Empty;
            Email = student.Email ?? string.Empty;
            PreviousSchoolAttended = student.PreviousSchoolAttended ?? string.Empty;
            FatherName = student.FatherName ?? string.Empty;
            FatherPhone = student.FatherPhone ?? string.Empty;
            FatherOccupation = student.FatherOccupation ?? string.Empty;
            MotherName = student.MotherName ?? string.Empty;
            MotherPhone = student.MotherPhone ?? string.Empty;
            EmergencyContactPhone = student.EmergencyContactPhone ?? string.Empty;
            AddressLine = student.AddressLine ?? string.Empty;
            City = student.City ?? string.Empty;
            State = student.State ?? string.Empty;
            PinCode = student.PinCode ?? string.Empty;
            IsHostelResident = student.IsHostelResident;

            var currentRecord = student.AcademicRecords.OrderByDescending(r => r.AcademicYearId).FirstOrDefault();
            if (currentRecord is not null)
            {
                _yearId = currentRecord.AcademicYearId;
                Classes.Clear();
                foreach (var classGrade in await _classSectionService.GetClassesAsync(_yearId))
                    Classes.Add(classGrade);

                SelectedClass = Classes.FirstOrDefault(c => c.Id == currentRecord.ClassGradeId);
                SelectedSection = SelectedClass?.Sections.FirstOrDefault(s => s.Id == currentRecord.SectionId);
                RollNumber = currentRecord.RollNumber ?? string.Empty;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedClassChanged(ClassGrade? value)
    {
        Sections.Clear();
        if (value is not null)
            foreach (var section in value.Sections) Sections.Add(section);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy || SelectedClass is null) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var request = new AdmissionRequest(
                FirstName.Trim(), LastName.Trim(),
                DateOnly.FromDateTime(DateOfBirth), Gender, Blank(BloodGroup), Blank(Religion), Category, Blank(GovernmentIdNumber),
                Blank(Phone), Blank(Email), Blank(PreviousSchoolAttended),
                Blank(FatherName), Blank(FatherPhone), Blank(FatherOccupation), Blank(MotherName), Blank(MotherPhone),
                Blank(EmergencyContactPhone), Blank(AddressLine), Blank(City), Blank(State), Blank(PinCode),
                _yearId, SelectedClass.Id, SelectedSection?.Id, Blank(RollNumber), DateOnly.FromDateTime(DateTime.Today),
                IsHostelResident, []);

            await _studentService.UpdateAsync(StudentId, request);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
