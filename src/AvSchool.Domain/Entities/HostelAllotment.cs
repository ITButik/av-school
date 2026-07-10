namespace AvSchool.Domain.Entities;

/// <summary>A student's assignment to a room/bed for a period. VacateDate == null means this row is the
/// student's currently-active allocation. DB-level filtered unique indexes (configured in AvSchool.Data)
/// enforce "at most one active allotment per student" and "at most one active occupant per bed" as a
/// backstop beneath the service-layer checks.</summary>
public class HostelAllotment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public int? BedNumber { get; set; }

    public DateOnly AllotmentDate { get; set; }
    public DateOnly? VacateDate { get; set; }

    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;

    public string? Notes { get; set; }
}
