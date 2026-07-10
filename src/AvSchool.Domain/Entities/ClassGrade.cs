namespace AvSchool.Domain.Entities;

public class ClassGrade
{
    public int Id { get; set; }
    public int AcademicYearId { get; set; }
    public AcademicYear AcademicYear { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public List<Section> Sections { get; set; } = [];
}
