namespace AvSchool.Domain.Entities;

/// <summary>One payment applied to one <see cref="StudentFeeCharge"/>. A UI line covering several months
/// explodes into one FeePaymentLine per month's charge, all under the same Receipt.</summary>
public class FeePaymentLine
{
    public int Id { get; set; }

    public int ReceiptId { get; set; }
    public Receipt Receipt { get; set; } = null!;

    public int StudentFeeChargeId { get; set; }
    public StudentFeeCharge StudentFeeCharge { get; set; } = null!;

    public decimal AmountPaid { get; set; }
    public string? Note { get; set; }
}
