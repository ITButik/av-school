using AvSchool.Data;
using AvSchool.Data.Auth;
using AvSchool.Data.Services;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Auth;

public class AuthServiceTests
{
    [Fact]
    public async Task Login_succeeds_with_correct_password_and_records_last_login()
    {
        using var testDb = new SqliteTestDatabase();
        var hasher = new BCryptPasswordHasher();
        var currentUser = new CurrentUserService();
        var clock = new SystemClock();

        await using (var seed = testDb.CreateContext())
        {
            seed.Users.Add(new User
            {
                FullName = "Meena Joshi",
                Username = "meena",
                PasswordHash = hasher.Hash("correct-horse"),
                Role = UserRole.Accountant,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            });
            await seed.SaveChangesAsync();
        }

        var factory = new SingleContextFactory(testDb);
        var auditLog = new AuditLogService(factory, currentUser, clock);
        var authService = new AuthService(factory, currentUser, hasher, auditLog, clock);

        var result = await authService.LoginAsync("meena", "correct-horse");

        Assert.True(result.Success);
        Assert.NotNull(result.User);
        Assert.True(currentUser.IsLoggedIn);
        Assert.NotNull(currentUser.CurrentUser!.LastLoginAtUtc);
    }

    [Fact]
    public async Task Login_fails_with_wrong_password()
    {
        using var testDb = new SqliteTestDatabase();
        var hasher = new BCryptPasswordHasher();
        var currentUser = new CurrentUserService();
        var clock = new SystemClock();

        await using (var seed = testDb.CreateContext())
        {
            seed.Users.Add(new User
            {
                FullName = "Meena Joshi",
                Username = "meena",
                PasswordHash = hasher.Hash("correct-horse"),
                Role = UserRole.Accountant,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            });
            await seed.SaveChangesAsync();
        }

        var factory = new SingleContextFactory(testDb);
        var auditLog = new AuditLogService(factory, currentUser, clock);
        var authService = new AuthService(factory, currentUser, hasher, auditLog, clock);

        var result = await authService.LoginAsync("meena", "wrong-password");

        Assert.False(result.Success);
        Assert.False(currentUser.IsLoggedIn);
    }

    [Fact]
    public async Task Login_fails_for_deactivated_user()
    {
        using var testDb = new SqliteTestDatabase();
        var hasher = new BCryptPasswordHasher();
        var currentUser = new CurrentUserService();
        var clock = new SystemClock();

        await using (var seed = testDb.CreateContext())
        {
            seed.Users.Add(new User
            {
                FullName = "Ritu Thapa",
                Username = "ritu",
                PasswordHash = hasher.Hash("some-password"),
                Role = UserRole.Clerk,
                IsActive = false,
                CreatedAtUtc = DateTime.UtcNow
            });
            await seed.SaveChangesAsync();
        }

        var factory = new SingleContextFactory(testDb);
        var auditLog = new AuditLogService(factory, currentUser, clock);
        var authService = new AuthService(factory, currentUser, hasher, auditLog, clock);

        var result = await authService.LoginAsync("ritu", "some-password");

        Assert.False(result.Success);
    }
}

/// <summary>Adapts the test fixture's single migrated SQLite file to IDbContextFactory, so services
/// under test (which require IDbContextFactory<AppDbContext>) can run against it directly.</summary>
internal sealed class SingleContextFactory : IDbContextFactory<AppDbContext>
{
    private readonly SqliteTestDatabase _testDb;

    public SingleContextFactory(SqliteTestDatabase testDb) => _testDb = testDb;

    public AppDbContext CreateDbContext() => _testDb.CreateContext();
}
