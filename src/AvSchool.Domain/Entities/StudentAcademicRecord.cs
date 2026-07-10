namespace AvSchool.Domain.Entities;

public class StudentAcademicRecord
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    public int ClassGradeId { get; set; }
    public ClassGrade ClassGrade { get; set; } = null!;

    public int? SectionId { get; set; }
    public Section? Section { get; set; }

    public string? RollNumber { get; set; }

    /// <summary>The prior year's record this one was promoted from, if any. Null for a student's admission-year record.</summary>
    public int? PromotedFromRecordId { get; set; }
    public StudentAcademicRecord? PromotedFromRecord { get; set; }
}
