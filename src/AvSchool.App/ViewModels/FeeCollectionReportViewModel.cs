using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace AvSchool.App.ViewModels;

public partial class FeeCollectionReportViewModel : ViewModelBase
{
    private readonly IReportService _reportService;

    [ObservableProperty] private DateTime _fromDateValue = DateTime.Today.AddDays(-6);
    [ObservableProperty] private DateTime _toDateValue = DateTime.Today;
    [ObservableProperty] private FeeCollectionReport? _report;

    public FeeCollectionReportViewModel(IReportService reportService)
    {
        _reportService = reportService;
        Title = "Fee Collection Report";
    }

    [RelayCommand]
    private async Task InitializeAsync() => await RunAsync();

    [RelayCommand]
    private void SetQuickRange(string range)
    {
        var today = DateTime.Today;
        (FromDateValue, ToDateValue) = range switch
        {
            "today" => (today, today),
            "week" => (today.AddDays(-6), today),
            "month" => (new DateTime(today.Year, today.Month, 1), today),
            "year" => (new DateTime(today.Year, 1, 1), today),
            _ => (FromDateValue, ToDateValue)
        };
        _ = RunAsync();
    }

    partial void OnFromDateValueChanged(DateTime value) => _ = RunAsync();
    partial void OnToDateValueChanged(DateTime value) => _ = RunAsync();

    [RelayCommand]
    private async Task RunAsync()
    {
        IsBusy = true;
        try
        {
            Report = await _reportService.GetFeeCollectionReportAsync(
                DateOnly.FromDateTime(FromDateValue), DateOnly.FromDateTime(ToDateValue));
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
            $"{r.ReceiptNumber}  {r.Date:d}  {r.StudentName}  {r.FeeCategoryLabel}  ₹{r.Amount:N0}  {r.PaymentMode}");

        var text = $"Fee Collection Report ({FromDateValue:d} - {ToDateValue:d})\n" +
                   $"Payments: {Report.PaymentCount}   Total collected: ₹{Report.TotalCollected:N0}\n\n" +
                   string.Join("\n", lines);

        await Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = "Fee Collection Report" });
    }
}
