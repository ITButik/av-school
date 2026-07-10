using System.Collections.ObjectModel;
using System.ComponentModel;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class FeeCollectionViewModel : ViewModelBase
{
    private readonly IFeeCollectionService _feeCollectionService;
    private readonly IStudentService _studentService;

    public IEnumerable<PaymentMode> AllPaymentModes => Enum.GetValues<PaymentMode>();

    [ObservableProperty] private int _studentId;
    [ObservableProperty] private Student? _student;

    public ObservableCollection<ChargeLineRow> ChargeLines { get; } = [];

    [ObservableProperty] private decimal _runningTotal;

    [ObservableProperty] private string _customDescription = string.Empty;
    [ObservableProperty] private string _customAmount = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReferenceRequired))]
    [NotifyPropertyChangedFor(nameof(IsChequeMode))]
    private PaymentMode _paymentMode = PaymentMode.Cash;

    [ObservableProperty] private string _referenceNumber = string.Empty;
    [ObservableProperty] private string _chequeNumber = string.Empty;
    [ObservableProperty] private string _bankName = string.Empty;
    [ObservableProperty] private string _notes = string.Empty;

    public bool IsReferenceRequired => PaymentMode is PaymentMode.Upi or PaymentMode.BankTransfer;
    public bool IsChequeMode => PaymentMode == PaymentMode.Cheque;

    public FeeCollectionViewModel(IFeeCollectionService feeCollectionService, IStudentService studentService)
    {
        _feeCollectionService = feeCollectionService;
        _studentService = studentService;
        Title = "Collect Fee";
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (StudentId == 0) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Student = await _studentService.GetDetailAsync(StudentId);
            await ReloadChargesAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadChargesAsync()
    {
        foreach (var row in ChargeLines) row.PropertyChanged -= OnLinePropertyChanged;
        ChargeLines.Clear();

        var charges = await _feeCollectionService.GetOutstandingChargesAsync(StudentId);
        foreach (var charge in charges)
        {
            var row = new ChargeLineRow(charge);
            row.PropertyChanged += OnLinePropertyChanged;
            ChargeLines.Add(row);
        }
        RecomputeRunningTotal();
    }

    private void OnLinePropertyChanged(object? sender, PropertyChangedEventArgs e) => RecomputeRunningTotal();

    private void RecomputeRunningTotal() =>
        RunningTotal = ChargeLines.Where(l => l.IsSelected).Sum(l => l.EnteredAmount);

    [RelayCommand]
    private async Task AddCustomChargeAsync()
    {
        if (IsBusy || string.IsNullOrWhiteSpace(CustomDescription) || !decimal.TryParse(CustomAmount, out var amount) || amount <= 0)
        {
            ErrorMessage = "Enter a description and a valid amount for the custom charge.";
            return;
        }

        IsBusy = true;
        try
        {
            await _feeCollectionService.AddCustomChargeAsync(StudentId, CustomDescription.Trim(), amount, DateOnly.FromDateTime(DateTime.Today));
            CustomDescription = string.Empty;
            CustomAmount = string.Empty;
            await ReloadChargesAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SubmitPaymentAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;

        var selected = ChargeLines.Where(l => l.IsSelected && l.EnteredAmount > 0).ToList();
        if (selected.Count == 0)
        {
            ErrorMessage = "Select at least one fee line and enter an amount.";
            return;
        }

        if (IsReferenceRequired && string.IsNullOrWhiteSpace(ReferenceNumber))
        {
            ErrorMessage = "A reference number is required for UPI and bank transfer payments.";
            return;
        }

        IsBusy = true;
        try
        {
            var request = new FeePaymentRequest(
                StudentId,
                PaymentMode,
                string.IsNullOrWhiteSpace(ReferenceNumber) ? null : ReferenceNumber.Trim(),
                string.IsNullOrWhiteSpace(ChequeNumber) ? null : ChequeNumber.Trim(),
                string.IsNullOrWhiteSpace(BankName) ? null : BankName.Trim(),
                string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
                DateOnly.FromDateTime(DateTime.Today),
                selected.Select(l => new FeePaymentLineRequest(l.Charge.Id, l.EnteredAmount)).ToList());

            var receipt = await _feeCollectionService.RecordPaymentAsync(request);
            await Shell.Current.GoToAsync(Routes.Receipt, new Dictionary<string, object> { ["receiptId"] = receipt.Id });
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
