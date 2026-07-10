using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

/// <summary>The executable version of the role-scope table (doc Section 2). Checked both when building
/// Shell navigation and independently inside every mutating service method, so a menu bug or a direct
/// route can never bypass access control.</summary>
public interface IPermissionService
{
    bool HasPermission(UserRole role, Permission permission);

    /// <summary>Throws if the current logged-in user's role lacks the permission.</summary>
    void EnsureCurrentUserHasPermission(Permission permission);
}
