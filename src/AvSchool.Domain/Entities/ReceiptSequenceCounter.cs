namespace AvSchool.Domain.Entities;

/// <summary>Durable, per-academic-year receipt counter. Lives in the same SQLite file that gets
/// backed up/restored, so it survives device changes without ever duplicating a receipt number.</summary>
public class ReceiptSequenceCounter
{
    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    public int LastReceiptNumber { get; set; }
}
