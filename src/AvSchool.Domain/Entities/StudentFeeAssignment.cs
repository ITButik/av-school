namespace AvSchool.Domain.Entities;

/// <summary>A per-student override of the class-wide <see cref="FeeStructure"/> rate for one category/year.</summary>
public class StudentFeeAssignment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    public int FeeCategoryId { get; set; }
    public FeeCategory FeeCategory { get; set; } = null!;

    public decimal MonthlyAmount { get; set; }
}
