using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace AvSchool.App.ViewModels;

public partial class PendingFeesReportViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly IAcademicYearService _academicYearService;
    private readonly IClassSectionService _classSectionService;

    private List<ClassGrade> _classGrades = [];

    public ObservableCollection<AcademicYear> Years { get; } = [];
    public ObservableCollection<FilterOption> Classes { get; } = [];
    public ObservableCollection<FilterOption> Sections { get; } = [];

    [ObservableProperty] private AcademicYear? _selectedYear;
    [ObservableProperty] private FilterOption? _selectedClass;
    [ObservableProperty] private FilterOption? _selectedSection;
    [ObservableProperty] private DateTime _asOfDateValue = DateTime.Today;
    [ObservableProperty] private PendingFeesReport? _report;

    public PendingFeesReportViewModel(
        IReportService reportService, IAcademicYearService academicYearService, IClassSectionService classSectionService)
    {
        _reportService = reportService;
        _academicYearService = academicYearService;
        _classSectionService = classSectionService;
        Title = "Pending Fees Report";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            Years.Clear();
            foreach (var year in await _academicYearService.GetAllAsync()) Years.Add(year);
            SelectedYear = Years.FirstOrDefault(y => y.IsCurrent) ?? Years.FirstOrDefault();
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedYearChanged(AcademicYear? value) => _ = LoadClassesAsync();

    partial void OnSelectedClassChanged(FilterOption? value)
    {
        Sections.Clear();
        Sections.Add(new FilterOption(null, "All sections"));
        var classGrade = value?.Id is int classId ? _classGrades.FirstOrDefault(c => c.Id == classId) : null;
        if (classGrade is not null)
            foreach (var section in classGrade.Sections) Sections.Add(new FilterOption(section.Id, section.Name));
        SelectedSection = Sections.FirstOrDefault();
        _ = RunAsync();
    }

    partial void OnSelectedSectionChanged(FilterOption? value) => _ = RunAsync();
    partial void OnAsOfDateValueChanged(DateTime value) => _ = RunAsync();

    private async Task LoadClassesAsync()
    {
        if (SelectedYear is null) return;
        _classGrades = await _classSectionService.GetClassesAsync(SelectedYear.Id);
        Classes.Clear();
        Classes.Add(new FilterOption(null, "All classes"));
        foreach (var classGrade in _classGrades) Classes.Add(new FilterOption(classGrade.Id, classGrade.Name));
        SelectedClass = Classes.FirstOrDefault();
    }

    [RelayCommand]
    private async Task RunAsync()
    {
        if (SelectedYear is null) return;
        IsBusy = true;
        try
        {
            Report = await _reportService.GetPendingFeesReportAsync(
                SelectedYear.Id, SelectedClass?.Id, SelectedSection?.Id, DateOnly.FromDateTime(AsOfDateValue));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShareAsync()
    {
        if (Report is null) return;

        var lines = Report.Rows.Select(r =>
            $"{r.AdmissionNumber}  {r.StudentName}  {r.ClassSectionLabel}  Hostel ₹{r.HostelDue:N0}  Other ₹{r.OtherDue:N0}  Total ₹{r.TotalDue:N0}");

        var text = $"Pending Fees Report (as of {AsOfDateValue:d})\n" +
                   $"Defaulters: {Report.DefaulterCount}   Grand total pending: ₹{Report.GrandTotalPending:N0}\n\n" +
                   string.Join("\n", lines);

        await Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = "Pending Fees Report" });
    }
}
