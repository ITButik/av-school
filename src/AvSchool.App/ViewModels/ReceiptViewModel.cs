using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(ReceiptId), "receiptId")]
public partial class ReceiptViewModel : ViewModelBase
{
    private readonly IFeeCollectionService _feeCollectionService;

    [ObservableProperty] private int _receiptId;
    [ObservableProperty] private Receipt? _receipt;

    public decimal RemainingBalance =>
        Receipt?.PaymentLines.Select(l => l.StudentFeeCharge).Distinct()
            .Sum(c => c!.AmountDue - c.AmountPaid) ?? 0m;

    public ReceiptViewModel(IFeeCollectionService feeCollectionService)
    {
        _feeCollectionService = feeCollectionService;
        Title = "Receipt";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (ReceiptId == 0) return;
        IsBusy = true;
        try
        {
            Receipt = await _feeCollectionService.GetReceiptAsync(ReceiptId);
            OnPropertyChanged(nameof(RemainingBalance));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShareAsync()
    {
        if (Receipt is null) return;

        var lines = Receipt.PaymentLines.Select(l =>
        {
            var charge = l.StudentFeeCharge;
            var name = charge?.FeeCategory?.Name ?? charge?.CustomDescription ?? "Other";
            var month = charge?.ChargeMonth is { } m ? $" ({m:MMM yyyy})" : string.Empty;
            return $"{name}{month}: ₹{l.AmountPaid:N0}";
        });

        var text =
            $"Receipt {Receipt.ReceiptNumber}\n" +
            $"Student: {Receipt.Student.FullName} ({Receipt.Student.AdmissionNumber})\n" +
            $"Date: {Receipt.PaymentDate:d}\n\n" +
            string.Join("\n", lines) +
            $"\n\nTotal paid: ₹{Receipt.TotalAmount:N0}\n" +
            (RemainingBalance > 0 ? $"Remaining balance: ₹{RemainingBalance:N0}\n" : string.Empty) +
            $"Mode: {Receipt.PaymentMode}" + (Receipt.ReferenceNumber is not null ? $" · {Receipt.ReferenceNumber}" : string.Empty) +
            $"\nCollected by: {Receipt.CollectedByUser.FullName}";

        await Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = $"Receipt {Receipt.ReceiptNumber}" });
    }

    [RelayCommand]
    private async Task ViewPastReceiptsAsync() => await Shell.Current.GoToAsync(Routes.RecentReceipts);
}
