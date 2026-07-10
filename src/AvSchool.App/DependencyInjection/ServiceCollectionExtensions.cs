using AvSchool.App.ViewModels;
using AvSchool.App.Views.Dashboard;
using AvSchool.App.Views.More;
using AvSchool.App.Views.Onboarding;
using AvSchool.App.Views.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace AvSchool.App.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAvSchoolApp(this IServiceCollection services)
    {
        services.AddTransient<App>();
        services.AddTransient<AppShell>();

        services.AddTransient<SetupViewModel>();
        services.AddTransient<WelcomeSetupPage>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginPage>();

        services.AddTransient<DashboardViewModel>();
        services.AddTransient<DashboardPage>();

        services.AddTransient<MoreViewModel>();
        services.AddTransient<MorePage>();

        services.AddTransient<SchoolSettingsViewModel>();
        services.AddTransient<SchoolSettingsPage>();

        return services;
    }
}
