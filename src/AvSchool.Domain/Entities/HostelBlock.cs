using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Entities;

/// <summary>Exists for data-model future-proofing; the app currently auto-seeds and uses exactly one block,
/// with no create/select UI (per agreed v1 scope).</summary>
public class HostelBlock
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public HostelBlockType Type { get; set; }

    public List<Room> Rooms { get; set; } = [];
}
