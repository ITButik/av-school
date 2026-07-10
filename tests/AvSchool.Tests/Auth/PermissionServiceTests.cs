using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using Xunit;

namespace AvSchool.Tests.Auth;

/// <summary>Table-driven allow/deny matrix pinning the client's role-scope table (doc Section 2) down
/// as executable spec.</summary>
public class PermissionServiceTests
{
    private readonly PermissionService _sut = new(new CurrentUserService());

    [Theory]
    [InlineData(UserRole.Admin, Permission.ManageUsers, true)]
    [InlineData(UserRole.Admin, Permission.CollectFees, true)]
    [InlineData(UserRole.Admin, Permission.ManageHostel, true)]
    [InlineData(UserRole.Accountant, Permission.CollectFees, true)]
    [InlineData(UserRole.Accountant, Permission.ManageFeeStructure, true)]
    [InlineData(UserRole.Accountant, Permission.ManageHostel, false)]
    [InlineData(UserRole.Accountant, Permission.ManageUsers, false)]
    [InlineData(UserRole.Warden, Permission.AllotHostel, true)]
    [InlineData(UserRole.Warden, Permission.ViewStudents, true)]
    [InlineData(UserRole.Warden, Permission.CollectFees, false)]
    [InlineData(UserRole.Clerk, Permission.ManageAdmissions, true)]
    [InlineData(UserRole.Clerk, Permission.IssueTc, true)]
    [InlineData(UserRole.Clerk, Permission.CollectFees, false)]
    [InlineData(UserRole.Clerk, Permission.ManageFeeStructure, false)]
    [InlineData(UserRole.Clerk, Permission.ManageHostel, false)]
    public void Role_permission_matrix_matches_the_documented_scope(UserRole role, Permission permission, bool expected)
    {
        Assert.Equal(expected, _sut.HasPermission(role, permission));
    }

    [Fact]
    public void EnsureCurrentUserHasPermission_throws_when_no_one_is_logged_in()
    {
        Assert.Throws<UnauthorizedAccessException>(() => _sut.EnsureCurrentUserHasPermission(Permission.ManageUsers));
    }
}
