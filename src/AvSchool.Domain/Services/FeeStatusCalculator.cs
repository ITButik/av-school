using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Services;

/// <summary>Computes fee status at read time from AmountDue/AmountPaid/DueDate. Never persist the
/// result — persisting "Overdue" would go stale the instant a day passes without a write.</summary>
public static class FeeStatusCalculator
{
    public static FeeStatus Compute(StudentFeeCharge charge, DateOnly asOfDate)
    {
        if (charge.IsWaived)
            return FeeStatus.Waived;

        if (charge.AmountPaid <= 0)
            return charge.DueDate < asOfDate ? FeeStatus.Overdue : FeeStatus.Pending;

        return charge.AmountPaid < charge.AmountDue ? FeeStatus.PartiallyPaid : FeeStatus.Paid;
    }

    public static decimal RemainingBalance(StudentFeeCharge charge) =>
        charge.IsWaived ? 0m : Math.Max(0m, charge.AmountDue - charge.AmountPaid);
}
