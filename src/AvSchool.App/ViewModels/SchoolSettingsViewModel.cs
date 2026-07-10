using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class SchoolSettingsViewModel : ViewModelBase
{
    private readonly ISchoolProfileService _schoolProfileService;
    private readonly IAcademicYearService _academicYearService;
    private readonly IClassSectionService _classSectionService;

    // Profile fields
    [ObservableProperty] private string _schoolName = string.Empty;
    [ObservableProperty] private string _registrationNumber = string.Empty;
    [ObservableProperty] private string _boardAffiliation = string.Empty;
    [ObservableProperty] private string _principalName = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _website = string.Empty;
    [ObservableProperty] private string _addressLine = string.Empty;
    [ObservableProperty] private string _city = string.Empty;
    [ObservableProperty] private string _state = string.Empty;
    [ObservableProperty] private string _pinCode = string.Empty;
    [ObservableProperty] private bool _feeDueReminderEnabled;
    [ObservableProperty] private bool _smsAlertsEnabled;
    [ObservableProperty] private string? _savedMessage;

    public ObservableCollection<AcademicYear> AcademicYears { get; } = [];
    public ObservableCollection<ClassGrade> Classes { get; } = [];

    [ObservableProperty] private AcademicYear? _currentAcademicYear;

    /// <summary>The year whose classes/sections are being viewed/edited — independent of which year is
    /// "current", so staff can review or amend a past or upcoming year's structure too.</summary>
    [ObservableProperty] private AcademicYear? _selectedClassesYear;

    [ObservableProperty] private string _newClassName = string.Empty;

    public SchoolSettingsViewModel(
        ISchoolProfileService schoolProfileService,
        IAcademicYearService academicYearService,
        IClassSectionService classSectionService)
    {
        _schoolProfileService = schoolProfileService;
        _academicYearService = academicYearService;
        _classSectionService = classSectionService;
        Title = "School Settings";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var profile = await _schoolProfileService.GetAsync();
            if (profile is not null)
            {
                SchoolName = profile.Name;
                RegistrationNumber = profile.RegistrationNumber ?? string.Empty;
                BoardAffiliation = profile.BoardAffiliation ?? string.Empty;
                PrincipalName = profile.PrincipalName ?? string.Empty;
                Phone = profile.Phone ?? string.Empty;
                Email = profile.Email ?? string.Empty;
                Website = profile.Website ?? string.Empty;
                AddressLine = profile.AddressLine ?? string.Empty;
                City = profile.City ?? string.Empty;
                State = profile.State ?? string.Empty;
                PinCode = profile.PinCode ?? string.Empty;
                FeeDueReminderEnabled = profile.FeeDueReminderEnabled;
                SmsAlertsEnabled = profile.SmsAlertsEnabled;
            }

            AcademicYears.Clear();
            foreach (var year in await _academicYearService.GetAllAsync())
                AcademicYears.Add(year);

            CurrentAcademicYear = AcademicYears.FirstOrDefault(y => y.IsCurrent);
            SelectedClassesYear = CurrentAcademicYear ?? AcademicYears.FirstOrDefault();
            await LoadClassesAsync(); // ensures classes are loaded before IsBusy clears, even though the
                                       // property-changed hook above also triggers a (harmless, idempotent) reload
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedClassesYearChanged(AcademicYear? value) => _ = LoadClassesAsync();

    private async Task LoadClassesAsync()
    {
        Classes.Clear();
        if (SelectedClassesYear is null) return;

        foreach (var classGrade in await _classSectionService.GetClassesAsync(SelectedClassesYear.Id))
            Classes.Add(classGrade);
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        if (IsBusy) return;
        if (string.IsNullOrWhiteSpace(SchoolName))
        {
            ErrorMessage = "School name is required.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _schoolProfileService.UpdateAsync(
                SchoolName.Trim(), Blank(RegistrationNumber), Blank(BoardAffiliation), Blank(PrincipalName),
                Blank(Phone), Blank(Email), Blank(Website), Blank(AddressLine), Blank(City), Blank(State), Blank(PinCode));

            await _schoolProfileService.UpdateNotificationPreferencesAsync(FeeDueReminderEnabled, SmsAlertsEnabled);

            SavedMessage = "Saved.";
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

    [RelayCommand]
    private async Task SetCurrentYearAsync(AcademicYear year)
    {
        if (IsBusy || year.IsCurrent) return;
        IsBusy = true;
        try
        {
            await _academicYearService.SetCurrentAsync(year.Id);
            await ReloadAcademicYearsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task StartNextAcademicYearAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var lastEnd = AcademicYears.Count > 0 ? AcademicYears.Max(y => y.EndDate) : DateOnly.FromDateTime(DateTime.Today);
            var start = lastEnd.AddDays(1);
            var end = start.AddYears(1).AddDays(-1);
            var name = $"{start.Year}-{(start.Year + 1) % 100:D2}";

            await _academicYearService.CreateAsync(name, start, end, setCurrent: true);
            await ReloadAcademicYearsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadAcademicYearsAsync()
    {
        AcademicYears.Clear();
        foreach (var year in await _academicYearService.GetAllAsync())
            AcademicYears.Add(year);

        CurrentAcademicYear = AcademicYears.FirstOrDefault(y => y.IsCurrent);
        SelectedClassesYear = AcademicYears.FirstOrDefault(y => y.Id == SelectedClassesYear?.Id) ?? CurrentAcademicYear;
        await LoadClassesAsync();
    }

    [RelayCommand]
    private async Task AddClassAsync()
    {
        if (IsBusy || SelectedClassesYear is null || string.IsNullOrWhiteSpace(NewClassName)) return;
        IsBusy = true;
        try
        {
            await _classSectionService.AddClassAsync(SelectedClassesYear.Id, NewClassName.Trim());
            NewClassName = string.Empty;
            await LoadClassesAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteClassAsync(ClassGrade classGrade)
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _classSectionService.DeleteClassAsync(classGrade.Id);
            await LoadClassesAsync();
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

    [RelayCommand]
    private async Task AddSectionAsync(ClassGrade classGrade)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var nextLetter = (char)('A' + classGrade.Sections.Count);
            await _classSectionService.AddSectionAsync(classGrade.Id, nextLetter.ToString());
            await LoadClassesAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteSectionAsync(Section section)
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _classSectionService.DeleteSectionAsync(section.Id);
            await LoadClassesAsync();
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
