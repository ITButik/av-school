using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(CategoryId), "categoryId")]
[QueryProperty(nameof(CategoryName), "categoryName")]
public partial class FeeCategoryRatesViewModel : ViewModelBase
{
    private readonly IFeeStructureService _feeStructureService;
    private readonly IAcademicYearService _academicYearService;
    private readonly IClassSectionService _classSectionService;

    private int _currentYearId;

    [ObservableProperty] private int _categoryId;
    [ObservableProperty] private string _categoryName = string.Empty;
    [ObservableProperty] private bool _isLocked;
    [ObservableProperty] private string? _savedMessage;

    public ObservableCollection<ClassRateRow> Rows { get; } = [];

    public FeeCategoryRatesViewModel(IFeeStructureService feeStructureService, IAcademicYearService academicYearService, IClassSectionService classSectionService)
    {
        _feeStructureService = feeStructureService;
        _academicYearService = academicYearService;
        _classSectionService = classSectionService;
        Title = "Fee Rates";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var year = await _academicYearService.GetCurrentAsync();
            if (year is null) return;
            _currentYearId = year.Id;

            IsLocked = await _feeStructureService.IsLockedAsync(CategoryId, _currentYearId);

            Rows.Clear();
            Rows.Add(new ClassRateRow { ClassGradeId = null, ClassName = "All classes" });

            var classes = await _classSectionService.GetClassesAsync(_currentYearId);
            foreach (var classGrade in classes)
                Rows.Add(new ClassRateRow { ClassGradeId = classGrade.Id, ClassName = classGrade.Name });

            // Fill in existing rates directly (bypassing the all-classes fallback) so each row shows only
            // its own explicit override, not the inherited value.
            var structures = await _feeStructureService.GetForYearAsync(_currentYearId);
            foreach (var row in Rows)
            {
                var existing = structures.FirstOrDefault(s => s.FeeCategoryId == CategoryId && s.ClassGradeId == row.ClassGradeId);
                if (existing is not null)
                {
                    row.AmountText = existing.Amount.ToString("0.##");
                    row.DueDayText = existing.DueDayOfMonth.ToString();
                }
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy || IsLocked) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            foreach (var row in Rows)
            {
                if (string.IsNullOrWhiteSpace(row.AmountText)) continue;
                if (!decimal.TryParse(row.AmountText, out var amount)) continue;
                if (!int.TryParse(row.DueDayText, out var dueDay)) dueDay = 10;

                await _feeStructureService.SetRateAsync(CategoryId, _currentYearId, row.ClassGradeId, amount, dueDay);
            }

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
    private async Task DeleteRateAsync(ClassRateRow row)
    {
        if (IsBusy || IsLocked) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _feeStructureService.DeleteRateAsync(CategoryId, _currentYearId, row.ClassGradeId);
            row.AmountText = string.Empty;
            SavedMessage = "Rate removed.";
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
