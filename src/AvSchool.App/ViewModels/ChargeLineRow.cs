using AvSchool.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvSchool.App.ViewModels;

public partial class ChargeLineRow : ObservableObject
{
    public StudentFeeCharge Charge { get; }

    public string Label
    {
        get
        {
            var name = Charge.FeeCategory?.Name ?? Charge.CustomDescription ?? "Other";
            return Charge.ChargeMonth is { } month ? $"{name} — {month:MMM yyyy}" : name;
        }
    }

    public decimal RemainingBalance => Charge.AmountDue - Charge.AmountPaid;

    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private string _amountText;

    public ChargeLineRow(StudentFeeCharge charge)
    {
        Charge = charge;
        _amountText = RemainingBalance.ToString("0.##");
    }

    public decimal EnteredAmount => decimal.TryParse(AmountText, out var amount) ? amount : 0m;
}
