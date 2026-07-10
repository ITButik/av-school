using System.Collections.ObjectModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class RecentReceiptsViewModel : ViewModelBase
{
    private readonly IFeeCollectionService _feeCollectionService;
    private readonly IFeeCategoryService _feeCategoryService;
    private readonly IClassSectionService _classSectionService;
    private readonly IAcademicYearService _academicYearService;

    public ObservableCollection<Receipt> Receipts { get; } = [];
    public ObservableCollection<FeeCategory> Categories { get; } = [];
    public ObservableCollection<ClassGrade> Classes { get; } = [];

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private FeeCategory? _selectedCategory;
    [ObservableProperty] private ClassGrade? _selectedClass;

    [ObservableProperty] private bool _useFromDate;
    [ObservableProperty] private DateTime _fromDateValue = DateTime.Today.AddMonths(-1);
    [ObservableProperty] private bool _useToDate;
    [ObservableProperty] private DateTime _toDateValue = DateTime.Today;

    public RecentReceiptsViewModel(
        IFeeCollectionService feeCollectionService,
        IFeeCategoryService feeCategoryService,
        IClassSectionService classSectionService,
        IAcademicYearService academicYearService)
    {
        _feeCollectionService = feeCollectionService;
        _feeCategoryService = feeCategoryService;
        _classSectionService = classSectionService;
        _academicYearService = academicYearService;
        Title = "Recent Transactions";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        Categories.Clear();
        foreach (var category in await _feeCategoryService.GetAllAsync())
            Categories.Add(category);

        Classes.Clear();
        var currentYear = await _academicYearService.GetCurrentAsync();
        if (currentYear is not null)
            foreach (var classGrade in await _classSectionService.GetClassesAsync(currentYear.Id))
                Classes.Add(classGrade);

        await SearchAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = SearchAsync();
    partial void OnSelectedCategoryChanged(FeeCategory? value) => _ = SearchAsync();
    partial void OnSelectedClassChanged(ClassGrade? value) => _ = SearchAsync();
    partial void OnUseFromDateChanged(bool value) => _ = SearchAsync();
    partial void OnFromDateValueChanged(DateTime value) => _ = SearchAsync();
    partial void OnUseToDateChanged(bool value) => _ = SearchAsync();
    partial void OnToDateValueChanged(DateTime value) => _ = SearchAsync();

    [RelayCommand]
    private async Task SearchAsync()
    {
        IsBusy = true;
        try
        {
            var filter = new ReceiptFilter(
                string.IsNullOrWhiteSpace(SearchText) ? null : SearchText,
                SelectedCategory?.Id,
                SelectedClass?.Id,
                UseFromDate ? DateOnly.FromDateTime(FromDateValue) : null,
                UseToDate ? DateOnly.FromDateTime(ToDateValue) : null);

            var receipts = await _feeCollectionService.SearchReceiptsAsync(filter);
            Receipts.Clear();
            foreach (var receipt in receipts) Receipts.Add(receipt);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedCategory = null;
        SelectedClass = null;
        UseFromDate = false;
        UseToDate = false;
    }

    [RelayCommand]
    private async Task OpenReceiptAsync(Receipt receipt)
    {
        await Shell.Current.GoToAsync(Routes.Receipt, new Dictionary<string, object> { ["receiptId"] = receipt.Id });
    }
}
