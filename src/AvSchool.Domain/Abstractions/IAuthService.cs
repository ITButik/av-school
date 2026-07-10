using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Abstractions;

public record AuthResult(bool Success, User? User, string? ErrorMessage);

public interface IAuthService
{
    Task<AuthResult> LoginAsync(string username, string password);
    void Logout();
}
