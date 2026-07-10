using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Domain.Abstractions;

public interface IUserManagementService
{
    Task<List<User>> GetAllUsersAsync();
    Task<User> CreateUserAsync(string fullName, string username, string? email, string? phone, string password, UserRole role);
    Task UpdateUserAsync(int userId, string fullName, string? email, string? phone, UserRole role);
    Task DeactivateUserAsync(int userId);
    Task ReactivateUserAsync(int userId);
}
