using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;

namespace AvSchool.Domain.Services;

public class CurrentUserService : ICurrentUserService
{
    public User? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser != null;

    public void SetCurrentUser(User user) => CurrentUser = user;
    public void Clear() => CurrentUser = null;
}
