using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class FeesHomeViewModel : ViewModelBase
{
    private readonly IFeeCollectionService _feeCollectionService;

    [ObservableProperty] private decimal _collectedToday;
    [ObservableProperty] private decimal _collectedThisMonth;
    [ObservableProperty] private decimal _totalOutstanding;
    [ObservableProperty] private int _defaulterCount;

    public FeesHomeViewModel(IFeeCollectionService feeCollectionService)
    {
        _feeCollectionService = feeCollectionService;
        Title = "Fees";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            var summary = await _feeCollectionService.GetDashboardSummaryAsync();
            CollectedToday = summary.CollectedToday;
            CollectedThisMonth = summary.CollectedThisMonth;
            TotalOutstanding = summary.TotalOutstanding;
            DefaulterCount = summary.DefaulterCount;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CollectFeeAsync() => await Shell.Current.GoToAsync(Routes.FeeCollectionSearch);

    [RelayCommand]
    private async Task ViewRecentTransactionsAsync() => await Shell.Current.GoToAsync(Routes.RecentReceipts);

    [RelayCommand]
    private async Task OpenFeeStructureAsync() => await Shell.Current.GoToAsync(Routes.FeeStructure);
}
