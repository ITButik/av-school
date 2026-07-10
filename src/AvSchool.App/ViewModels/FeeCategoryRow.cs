namespace AvSchool.App.ViewModels;

public class FeeCategoryRow
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string RecurrenceLabel { get; init; } = string.Empty;
    public bool IsHostelSpecific { get; init; }
    public bool IsLocked { get; init; }
    public string RateSummary { get; init; } = string.Empty;
}
