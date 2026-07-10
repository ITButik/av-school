namespace AvSchool.Domain.Abstractions;

/// <summary>Abstraction over "now" so status/overdue logic and receipt-numbering-over-time are
/// deterministically unit-testable without touching the real system clock.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
    DateOnly Today { get; }
}
