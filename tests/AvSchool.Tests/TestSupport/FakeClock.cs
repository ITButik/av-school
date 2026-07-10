using AvSchool.Domain.Abstractions;

namespace AvSchool.Tests.TestSupport;

public class FakeClock : IClock
{
    public DateOnly Today { get; set; }
    public DateTime UtcNow => Today.ToDateTime(TimeOnly.MinValue);

    public FakeClock(DateOnly today) => Today = today;
}
