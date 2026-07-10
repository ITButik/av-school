using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using Xunit;

namespace AvSchool.Tests.Fees;

public class FeeStatusCalculatorTests
{
    private static readonly DateOnly AsOf = new(2026, 7, 10);

    private static StudentFeeCharge Charge(decimal due, decimal paid, DateOnly dueDate, bool waived = false) => new()
    {
        AmountDue = due,
        AmountPaid = paid,
        DueDate = dueDate,
        IsWaived = waived
    };

    [Fact]
    public void Unpaid_charge_not_yet_due_is_pending()
    {
        var charge = Charge(1000m, 0m, dueDate: AsOf.AddDays(5));
        Assert.Equal(FeeStatus.Pending, FeeStatusCalculator.Compute(charge, AsOf));
    }

    [Fact]
    public void Unpaid_charge_past_due_date_is_overdue()
    {
        var charge = Charge(1000m, 0m, dueDate: AsOf.AddDays(-1));
        Assert.Equal(FeeStatus.Overdue, FeeStatusCalculator.Compute(charge, AsOf));
    }

    [Fact]
    public void Overdue_status_flips_purely_from_the_clock_advancing_no_write_required()
    {
        var charge = Charge(1000m, 0m, dueDate: AsOf.AddDays(1));
        Assert.Equal(FeeStatus.Pending, FeeStatusCalculator.Compute(charge, AsOf));
        Assert.Equal(FeeStatus.Overdue, FeeStatusCalculator.Compute(charge, AsOf.AddDays(2)));
    }

    [Fact]
    public void Partial_payment_is_partially_paid_with_correct_remaining_balance()
    {
        var charge = Charge(1000m, 400m, dueDate: AsOf.AddDays(5));
        Assert.Equal(FeeStatus.PartiallyPaid, FeeStatusCalculator.Compute(charge, AsOf));
        Assert.Equal(600m, FeeStatusCalculator.RemainingBalance(charge));
    }

    [Fact]
    public void Full_payment_is_paid_with_zero_remaining_balance()
    {
        var charge = Charge(1000m, 1000m, dueDate: AsOf.AddDays(-10));
        Assert.Equal(FeeStatus.Paid, FeeStatusCalculator.Compute(charge, AsOf));
        Assert.Equal(0m, FeeStatusCalculator.RemainingBalance(charge));
    }

    [Fact]
    public void Waived_charge_is_waived_and_excluded_from_outstanding_regardless_of_amounts()
    {
        var charge = Charge(1000m, 0m, dueDate: AsOf.AddDays(-10), waived: true);
        Assert.Equal(FeeStatus.Waived, FeeStatusCalculator.Compute(charge, AsOf));
        Assert.Equal(0m, FeeStatusCalculator.RemainingBalance(charge));
    }
}
