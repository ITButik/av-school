namespace AvSchool.Domain.Entities;

public class Section
{
    public int Id { get; set; }
    public int ClassGradeId { get; set; }
    public ClassGrade ClassGrade { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
}
