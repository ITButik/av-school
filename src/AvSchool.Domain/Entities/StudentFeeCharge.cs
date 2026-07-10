namespace AvSchool.Domain.Entities;

/// <summary>One row per thing owed. Status is never stored here — compute it at read time via FeeStatusCalculator.</summary>
public class StudentFeeCharge
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    /// <summary>Null for a custom/"other" charge described by <see cref="CustomDescription"/>.</summary>
    public int? FeeCategoryId { get; set; }
    public FeeCategory? FeeCategory { get; set; }
    public string? CustomDescription { get; set; }

    /// <summary>First-of-month date for a monthly charge; null for a one-time/custom charge.</summary>
    public DateOnly? ChargeMonth { get; set; }
    public DateOnly DueDate { get; set; }

    /// <summary>Snapshotted at creation time so later rate edits never retroactively change what was already charged.</summary>
    public decimal AmountDue { get; set; }
    public decimal AmountPaid { get; set; }

    public bool IsWaived { get; set; }
    public string? WaivedReason { get; set; }

    public List<FeePaymentLine> PaymentLines { get; set; } = [];
}
