using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Entities;

public class FeeCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public FeeRecurrence Recurrence { get; set; }
    public bool IsHostelSpecific { get; set; }
    public bool IsActive { get; set; } = true;

    public List<FeeStructure> FeeStructures { get; set; } = [];
}
