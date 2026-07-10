using AvSchool.Domain.Abstractions;
using CommunityToolkit.Mvvm.Input;

namespace AvSchool.App.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;

    public string WelcomeMessage => _currentUserService.CurrentUser is { } user
        ? $"Welcome, {user.FullName} ({user.Role})"
        : string.Empty;

    public DashboardViewModel(IAuthService authService, ICurrentUserService currentUserService)
    {
        _authService = authService;
        _currentUserService = currentUserService;
        Title = "Home";
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _authService.Logout();
        await Shell.Current.GoToAsync($"//{Routes.Login}");
    }
}
