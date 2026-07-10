using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class FeeStructureViewModel : ViewModelBase
{
    private readonly IFeeCategoryService _feeCategoryService;
    private readonly IFeeStructureService _feeStructureService;
    private readonly IAcademicYearService _academicYearService;

    public ObservableCollection<FeeCategoryRow> Categories { get; } = [];
    public ObservableCollection<AcademicYear> OtherYears { get; } = [];

    [ObservableProperty] private string _newCategoryName = string.Empty;
    [ObservableProperty] private bool _newCategoryIsHostelSpecific;
    [ObservableProperty] private bool _newCategoryIsOneTime;
    [ObservableProperty] private AcademicYear? _copyFromYear;
    [ObservableProperty] private string? _savedMessage;

    private int _currentYearId;

    public FeeStructureViewModel(IFeeCategoryService feeCategoryService, IFeeStructureService feeStructureService, IAcademicYearService academicYearService)
    {
        _feeCategoryService = feeCategoryService;
        _feeStructureService = feeStructureService;
        _academicYearService = academicYearService;
        Title = "Fee Structure";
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
            if (year is null)
            {
                ErrorMessage = "No current academic year is set up.";
                return;
            }
            _currentYearId = year.Id;

            OtherYears.Clear();
            foreach (var y in (await _academicYearService.GetAllAsync()).Where(y => y.Id != _currentYearId))
                OtherYears.Add(y);

            var categories = await _feeCategoryService.GetAllAsync();
            var structures = await _feeStructureService.GetForYearAsync(_currentYearId);

            Categories.Clear();
            foreach (var category in categories)
            {
                var isLocked = await _feeStructureService.IsLockedAsync(category.Id, _currentYearId);
                var allClassesRate = structures.FirstOrDefault(s => s.FeeCategoryId == category.Id && s.ClassGradeId == null);
                var hasClassSpecific = structures.Any(s => s.FeeCategoryId == category.Id && s.ClassGradeId != null);

                var summary = allClassesRate is not null
                    ? $"₹{allClassesRate.Amount:N0} for all classes · due on {allClassesRate.DueDayOfMonth}"
                    : hasClassSpecific ? "Varies by class" : "No rate set yet";

                Categories.Add(new FeeCategoryRow
                {
                    Id = category.Id,
                    Name = category.Name,
                    RecurrenceLabel = category.Recurrence == FeeRecurrence.Monthly ? "Monthly" : "One-time",
                    IsHostelSpecific = category.IsHostelSpecific,
                    IsLocked = isLocked,
                    RateSummary = summary
                });
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddCategoryAsync()
    {
        if (IsBusy || string.IsNullOrWhiteSpace(NewCategoryName)) return;
        IsBusy = true;
        try
        {
            await _feeCategoryService.CreateAsync(
                NewCategoryName.Trim(),
                NewCategoryIsOneTime ? FeeRecurrence.OneTime : FeeRecurrence.Monthly,
                NewCategoryIsHostelSpecific);

            NewCategoryName = string.Empty;
            NewCategoryIsHostelSpecific = false;
            NewCategoryIsOneTime = false;
            await InitializeAsync();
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
    private async Task DeleteCategoryAsync(FeeCategoryRow row)
    {
        if (IsBusy) return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Delete fee category",
            $"Delete \"{row.Name}\"? This can't be undone.",
            "Delete", "Cancel");
        if (!confirmed) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _feeCategoryService.DeleteAsync(row.Id);
            await InitializeAsync();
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
    private async Task CopyForwardAsync()
    {
        if (IsBusy || CopyFromYear is null) return;
        IsBusy = true;
        ErrorMessage = null;
        SavedMessage = null;
        try
        {
            var copied = await _feeStructureService.CopyFromYearAsync(CopyFromYear.Id, _currentYearId);
            SavedMessage = copied > 0 ? $"Copied {copied} rate(s) from {CopyFromYear.Name}." : $"Nothing to copy — every category already has a rate this year.";
            await InitializeAsync();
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
    private async Task OpenAsync(FeeCategoryRow row)
    {
        await Shell.Current.GoToAsync(Routes.FeeCategoryRates, new Dictionary<string, object>
        {
            ["categoryId"] = row.Id,
            ["categoryName"] = row.Name
        });
    }
}
