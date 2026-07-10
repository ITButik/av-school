using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class ClassPromotionViewModel : ViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IAcademicYearService _academicYearService;
    private readonly IClassSectionService _classSectionService;

    public ObservableCollection<AcademicYear> Years { get; } = [];
    public ObservableCollection<ClassGrade> FromClasses { get; } = [];
    public ObservableCollection<ClassGrade> ToClasses { get; } = [];
    public ObservableCollection<Section> ToSections { get; } = [];
    public ObservableCollection<SelectableStudentRow> Students { get; } = [];

    [ObservableProperty] private AcademicYear? _fromYear;
    [ObservableProperty] private ClassGrade? _fromClass;
    [ObservableProperty] private AcademicYear? _toYear;
    [ObservableProperty] private ClassGrade? _toClass;
    [ObservableProperty] private Section? _toSection;
    [ObservableProperty] private string? _resultMessage;

    public ClassPromotionViewModel(IStudentService studentService, IAcademicYearService academicYearService, IClassSectionService classSectionService)
    {
        _studentService = studentService;
        _academicYearService = academicYearService;
        _classSectionService = classSectionService;
        Title = "Promote Class";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            Years.Clear();
            foreach (var year in await _academicYearService.GetAllAsync()) Years.Add(year);

            // The normal workflow is: start the next academic year (making it current), then promote
            // students from the prior year INTO it — so "to" defaults to current, not "from". Getting
            // this backwards meant promoted students didn't show up under their new class in the
            // Students tab (which always lists the current year's roster), even though their new
            // academic record was created correctly.
            ToYear = Years.FirstOrDefault(y => y.IsCurrent) ?? Years.FirstOrDefault();
            FromYear = Years.Where(y => y.Id != ToYear?.Id).OrderByDescending(y => y.StartDate).FirstOrDefault() ?? ToYear;
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnFromYearChanged(AcademicYear? value) => _ = LoadFromClassesAsync();
    partial void OnToYearChanged(AcademicYear? value) => _ = LoadToClassesAsync();
    partial void OnFromClassChanged(ClassGrade? value) => _ = LoadStudentsAsync();

    partial void OnToClassChanged(ClassGrade? value)
    {
        ToSections.Clear();
        ToSection = null;
        if (value is not null)
            foreach (var section in value.Sections) ToSections.Add(section);
    }

    private async Task LoadFromClassesAsync()
    {
        FromClasses.Clear();
        if (FromYear is null) return;
        foreach (var classGrade in await _classSectionService.GetClassesAsync(FromYear.Id))
            FromClasses.Add(classGrade);
    }

    private async Task LoadToClassesAsync()
    {
        ToClasses.Clear();
        if (ToYear is null) return;
        foreach (var classGrade in await _classSectionService.GetClassesAsync(ToYear.Id))
            ToClasses.Add(classGrade);
    }

    private async Task LoadStudentsAsync()
    {
        Students.Clear();
        if (FromYear is null || FromClass is null) return;

        var results = await _studentService.SearchAsync(FromYear.Id, null, StudentFilter.Active, FromClass.Id);
        foreach (var item in results) Students.Add(new SelectableStudentRow(item));
    }

    [RelayCommand]
    private async Task PromoteAsync()
    {
        if (IsBusy || ToYear is null || ToClass is null) return;

        if (FromYear is not null && ToYear.Id == FromYear.Id)
        {
            ErrorMessage = "Promoting within the same academic year isn't supported — pick a different \"to\" year (create one from School Settings first if needed).";
            return;
        }

        var selected = Students.Where(s => s.IsSelected).Select(s => s.Item.Id).ToList();
        if (selected.Count == 0)
        {
            ErrorMessage = "Select at least one student to promote.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _studentService.PromoteClassAsync(selected, ToYear.Id, ToClass.Id, ToSection?.Id);
            ResultMessage = $"Promoted {selected.Count} student(s) to {ToClass.Name}" + (ToSection is not null ? $"-{ToSection.Name}" : string.Empty) + $" for {ToYear.Name}.";
            await LoadStudentsAsync();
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
}
