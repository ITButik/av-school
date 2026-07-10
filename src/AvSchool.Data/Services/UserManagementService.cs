using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class UserManagementService : IUserManagementService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditLogService _auditLogService;
    private readonly IClock _clock;

    public UserManagementService(
        IDbContextFactory<AppDbContext> contextFactory,
        IPermissionService permissionService,
        IPasswordHasher passwordHasher,
        IAuditLogService auditLogService,
        IClock clock)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
        _passwordHasher = passwordHasher;
        _auditLogService = auditLogService;
        _clock = clock;
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageUsers);

        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.Users.OrderBy(u => u.FullName).ToListAsync();
    }

    public async Task<User> CreateUserAsync(string fullName, string username, string? email, string? phone, string password, UserRole role)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageUsers);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var user = new User
        {
            FullName = fullName,
            Username = username,
            Email = email,
            Phone = phone,
            PasswordHash = _passwordHasher.Hash(password),
            Role = role,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.UserCreated, $"Created user '{username}' ({role}).", nameof(User), user.Id);
        return user;
    }

    public async Task UpdateUserAsync(int userId, string fullName, string? email, string? phone, UserRole role)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageUsers);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var user = await db.Users.FindAsync(userId) ?? throw new InvalidOperationException("User not found.");

        user.FullName = fullName;
        user.Email = email;
        user.Phone = phone;
        user.Role = role;

        await db.SaveChangesAsync();
    }

    public async Task DeactivateUserAsync(int userId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageUsers);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var user = await db.Users.FindAsync(userId) ?? throw new InvalidOperationException("User not found.");

        user.IsActive = false;
        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.UserDeactivated, $"Deactivated user '{user.Username}'.", nameof(User), user.Id);
    }

    public async Task ReactivateUserAsync(int userId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageUsers);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var user = await db.Users.FindAsync(userId) ?? throw new InvalidOperationException("User not found.");

        user.IsActive = true;
        await db.SaveChangesAsync();

        await _auditLogService.LogAsync(AuditActionType.UserReactivated, $"Reactivated user '{user.Username}'.", nameof(User), user.Id);
    }
}
