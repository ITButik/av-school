using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public enum AdmissionStep
{
    Personal,
    Parent,
    Academic,
    Hostel,
    Fees
}

public partial class AdmissionViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _academicYearService;
    private readonly IClassSectionService _classSectionService;
    private readonly IFeeCategoryService _feeCategoryService;
    private readonly IFeeStructureService _feeStructureService;

    private int _yearId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPersonalStep))]
    [NotifyPropertyChangedFor(nameof(IsParentStep))]
    [NotifyPropertyChangedFor(nameof(IsAcademicStep))]
    [NotifyPropertyChangedFor(nameof(IsHostelStep))]
    [NotifyPropertyChangedFor(nameof(IsFeesStep))]
    private AdmissionStep _step = AdmissionStep.Personal;

    public bool IsPersonalStep => Step == AdmissionStep.Personal;
    public bool IsParentStep => Step == AdmissionStep.Parent;
    public bool IsAcademicStep => Step == AdmissionStep.Academic;
    public bool IsHostelStep => Step == AdmissionStep.Hostel;
    public bool IsFeesStep => Step == AdmissionStep.Fees;

    public static IEnumerable<Gender> AllGenders => Enum.GetValues<Gender>();
    public static IEnumerable<StudentCategory> AllCategories => Enum.GetValues<StudentCategory>();

    // Personal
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

    // Parent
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

    // Academic
    public ObservableCollection<ClassGrade> Classes { get; } = [];
    public ObservableCollection<Section> Sections { get; } = [];
    [ObservableProperty] private ClassGrade? _selectedClass;
    [ObservableProperty] private Section? _selectedSection;
    [ObservableProperty] private string _rollNumber = string.Empty;
    [ObservableProperty] private DateTime _admissionDate = DateTime.Today;

    // Hostel
    [ObservableProperty] private bool _isHostelResident;

    // Fees
    public ObservableCollection<FeeAssignmentRow> FeeRows { get; } = [];

    public AdmissionViewModel(
        IStudentService studentService,
        IAcademicYearService academicYearService,
        IClassSectionService classSectionService,
        IFeeCategoryService feeCategoryService,
        IFeeStructureService feeStructureService)
    {
        _studentService = studentService;
        _academicYearService = academicYearService;
        _classSectionService = classSectionService;
        _feeCategoryService = feeCategoryService;
        _feeStructureService = feeStructureService;
        Title = "New Admission";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        var year = await _academicYearService.GetCurrentAsync();
        if (year is null)
        {
            ErrorMessage = "No current academic year is set up.";
            return;
        }
        _yearId = year.Id;

        Classes.Clear();
        foreach (var classGrade in await _classSectionService.GetClassesAsync(_yearId))
            Classes.Add(classGrade);
    }

    partial void OnSelectedClassChanged(ClassGrade? value)
    {
        Sections.Clear();
        SelectedSection = null;
        if (value is not null)
            foreach (var section in value.Sections) Sections.Add(section);

        _ = RefreshFeeRowsAsync();
    }

    partial void OnIsHostelResidentChanged(bool value) => _ = RefreshFeeRowsAsync();

    private async Task RefreshFeeRowsAsync()
    {
        if (SelectedClass is null) return;

        var previousAmounts = FeeRows.ToDictionary(r => r.FeeCategoryId, r => r.AmountText);
        FeeRows.Clear();

        var categories = await _feeCategoryService.GetAllAsync();
        foreach (var category in categories.Where(c => c.IsActive && (!c.IsHostelSpecific || IsHostelResident)))
        {
            var rate = await _feeStructureService.GetApplicableRateAsync(category.Id, _yearId, SelectedClass.Id);
            var amountText = previousAmounts.TryGetValue(category.Id, out var prior)
                ? prior
                : rate?.ToString("0.##") ?? string.Empty;

            FeeRows.Add(new FeeAssignmentRow { FeeCategoryId = category.Id, Name = category.Name, AmountText = amountText });
        }
    }

    [RelayCommand]
    private void Next()
    {
        ErrorMessage = null;

        if (IsPersonalStep && (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName)))
        {
            ErrorMessage = "First and last name are required.";
            return;
        }

        if (IsAcademicStep && SelectedClass is null)
        {
            ErrorMessage = "Select a class.";
            return;
        }

        if (Step == AdmissionStep.Fees) return;
        Step = (AdmissionStep)((int)Step + 1);
    }

    [RelayCommand]
    private void Back()
    {
        ErrorMessage = null;
        if (Step == AdmissionStep.Personal) return;
        Step = (AdmissionStep)((int)Step - 1);
    }

    [RelayCommand]
    private async Task CompleteAdmissionAsync()
    {
        if (IsBusy || SelectedClass is null) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var feeAssignments = FeeRows
                .Where(r => decimal.TryParse(r.AmountText, out _))
                .Select(r => new AdmissionFeeAssignment(r.FeeCategoryId, decimal.Parse(r.AmountText)))
                .ToList();

            var request = new AdmissionRequest(
                FirstName.Trim(), LastName.Trim(),
                DateOnly.FromDateTime(DateOfBirth), Gender, Blank(BloodGroup), Blank(Religion), Category, Blank(GovernmentIdNumber),
                Blank(Phone), Blank(Email), Blank(PreviousSchoolAttended),
                Blank(FatherName), Blank(FatherPhone), Blank(FatherOccupation), Blank(MotherName), Blank(MotherPhone),
                Blank(EmergencyContactPhone), Blank(AddressLine), Blank(City), Blank(State), Blank(PinCode),
                _yearId, SelectedClass.Id, SelectedSection?.Id, Blank(RollNumber), DateOnly.FromDateTime(AdmissionDate),
                IsHostelResident, feeAssignments);

            var student = await _studentService.AdmitAsync(request);

            await Shell.Current.GoToAsync(Routes.AdmissionSummary, new Dictionary<string, object> { ["studentId"] = student.Id });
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
