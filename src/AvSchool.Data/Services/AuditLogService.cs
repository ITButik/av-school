using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class AuditLogService : IAuditLogService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly IClock _clock;

    public AuditLogService(IDbContextFactory<AppDbContext> contextFactory, ICurrentUserService currentUserService, IClock clock)
    {
        _contextFactory = contextFactory;
        _currentUserService = currentUserService;
        _clock = clock;
    }

    public async Task LogAsync(AuditActionType actionType, string summary, string? entityType = null, int? entityId = null, string? detailsJson = null)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        db.AuditLogs.Add(new AuditLog
        {
            TimestampUtc = _clock.UtcNow,
            UserId = _currentUserService.CurrentUser?.Id,
            ActionType = actionType,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary,
            DetailsJson = detailsJson
        });

        await db.SaveChangesAsync();
    }
}
