namespace AvSchool.Domain.Entities;

public class FeeStructure
{
    public int Id { get; set; }

    public int FeeCategoryId { get; set; }
    public FeeCategory FeeCategory { get; set; } = null!;

    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    /// <summary>Null means the amount applies to all classes; set means it applies only to this class.</summary>
    public int? ClassGradeId { get; set; }
    public ClassGrade? ClassGrade { get; set; }

    public decimal Amount { get; set; }
    public int DueDayOfMonth { get; set; }
    public bool IsActive { get; set; } = true;
}
