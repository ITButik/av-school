using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class AuthService : IAuthService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditLogService _auditLogService;
    private readonly IClock _clock;

    public AuthService(
        IDbContextFactory<AppDbContext> contextFactory,
        ICurrentUserService currentUserService,
        IPasswordHasher passwordHasher,
        IAuditLogService auditLogService,
        IClock clock)
    {
        _contextFactory = contextFactory;
        _currentUserService = currentUserService;
        _passwordHasher = passwordHasher;
        _auditLogService = auditLogService;
        _clock = clock;
    }

    public async Task<AuthResult> LoginAsync(string username, string password)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user is null || !user.IsActive || !_passwordHasher.Verify(password, user.PasswordHash))
            return new AuthResult(false, null, "Incorrect username or password.");

        user.LastLoginAtUtc = _clock.UtcNow;
        await db.SaveChangesAsync();

        _currentUserService.SetCurrentUser(user);
        return new AuthResult(true, user, null);
    }

    public void Logout() => _currentUserService.Clear();
}
