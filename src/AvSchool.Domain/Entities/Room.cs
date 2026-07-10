using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Entities;

public class Room
{
    public int Id { get; set; }

    public int HostelBlockId { get; set; }
    public HostelBlock HostelBlock { get; set; } = null!;

    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public RoomType Type { get; set; }
    public int BedCapacity { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }

    public List<HostelAllotment> Allotments { get; set; } = [];
}
