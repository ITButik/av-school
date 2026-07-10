using AvSchool.Domain.Services;
using Xunit;

namespace AvSchool.Tests.Setup;

public class AcademicYearCalculatorTests
{
    [Theory]
    [InlineData(2026, 7, 10, "2026-27", 2026, 4, 1, 2027, 3, 31)]
    [InlineData(2026, 4, 1, "2026-27", 2026, 4, 1, 2027, 3, 31)]
    [InlineData(2026, 3, 31, "2025-26", 2025, 4, 1, 2026, 3, 31)]
    [InlineData(2026, 1, 15, "2025-26", 2025, 4, 1, 2026, 3, 31)]
    public void Computes_the_Indian_academic_year_for_a_given_date(
        int y, int m, int d, string expectedName,
        int startY, int startM, int startD, int endY, int endM, int endD)
    {
        var result = AcademicYearCalculator.ComputeForDate(new DateOnly(y, m, d));

        Assert.Equal(expectedName, result.Name);
        Assert.Equal(new DateOnly(startY, startM, startD), result.Start);
        Assert.Equal(new DateOnly(endY, endM, endD), result.End);
    }
}
