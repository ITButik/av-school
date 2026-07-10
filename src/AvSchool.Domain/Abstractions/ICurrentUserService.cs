using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

/// <summary>Holds the logged-in user for the app process lifetime. Every mutating service reads this
/// to stamp attribution (CollectedByUserId, CreatedByUserId, AuditLog.UserId).</summary>
public interface ICurrentUserService
{
    User? CurrentUser { get; }
    bool IsLoggedIn { get; }

    void SetCurrentUser(User user);
    void Clear();
}
