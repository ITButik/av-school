using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

public interface IAuditLogService
{
    Task LogAsync(AuditActionType actionType, string summary, string? entityType = null, int? entityId = null, string? detailsJson = null);
}
