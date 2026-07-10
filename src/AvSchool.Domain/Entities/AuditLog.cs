using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Entities;

public class AuditLog
{
    public int Id { get; set; }

    public DateTime TimestampUtc { get; set; }

    public int? UserId { get; set; }
    public User? User { get; set; }

    public AuditActionType ActionType { get; set; }
    public string? EntityType { get; set; }
    public int? EntityId { get; set; }

    public string Summary { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }
}
