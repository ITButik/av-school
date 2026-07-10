namespace AvSchool.Domain.Services;

/// <summary>Pure Indian academic-year (April-March) convention logic (FR-3), kept separate from
/// AcademicYearService so it's testable without touching the database.</summary>
public static class AcademicYearCalculator
{
    public static (string Name, DateOnly Start, DateOnly End) ComputeForDate(DateOnly today)
    {
        var startYear = today.Month >= 4 ? today.Year : today.Year - 1;
        var start = new DateOnly(startYear, 4, 1);
        var end = new DateOnly(startYear + 1, 3, 31);
        var name = $"{startYear}-{(startYear + 1) % 100:D2}";
        return (name, start, end);
    }
}
