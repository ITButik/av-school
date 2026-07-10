using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Services;

public class PermissionService : IPermissionService
{
    private static readonly Dictionary<UserRole, HashSet<Permission>> RolePermissions = new()
    {
        [UserRole.Admin] = [.. Enum.GetValues<Permission>()],

        [UserRole.Accountant] =
        [
            Permission.ViewStudents,
            Permission.ViewFees,
            Permission.ManageFeeStructure,
            Permission.CollectFees,
            Permission.ViewFeeReports,
            Permission.ViewReports
        ],

        [UserRole.Warden] =
        [
            Permission.ViewStudents,
            Permission.ViewHostel,
            Permission.ManageHostel,
            Permission.AllotHostel,
            Permission.ViewReports
        ],

        [UserRole.Clerk] =
        [
            Permission.ViewStudents,
            Permission.ManageStudents,
            Permission.ManageAdmissions,
            Permission.IssueTc,
            Permission.PromoteClass
        ]
    };

    private readonly ICurrentUserService _currentUserService;

    public PermissionService(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    public bool HasPermission(UserRole role, Permission permission) =>
        RolePermissions.TryGetValue(role, out var permissions) && permissions.Contains(permission);

    public void EnsureCurrentUserHasPermission(Permission permission)
    {
        var user = _currentUserService.CurrentUser
            ?? throw new UnauthorizedAccessException("No user is logged in.");

        if (!HasPermission(user.Role, permission))
            throw new UnauthorizedAccessException($"Role '{user.Role}' does not have permission '{permission}'.");
    }
}
