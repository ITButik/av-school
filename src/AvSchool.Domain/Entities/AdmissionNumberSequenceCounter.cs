namespace AvSchool.Domain.Entities;

/// <summary>Durable, per-academic-year admission number counter (same rationale as ReceiptSequenceCounter).</summary>
public class AdmissionNumberSequenceCounter
{
    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    public int LastAdmissionNumber { get; set; }
}
