using AvSchool.App.ViewModels;
using AvSchool.App.Views.Dashboard;
using AvSchool.App.Views.Onboarding;
using Microsoft.Extensions.DependencyInjection;

namespace AvSchool.App.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAvSchoolApp(this IServiceCollection services)
    {
        services.AddTransient<App>();
        services.AddTransient<AppShell>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginPage>();

        services.AddTransient<DashboardViewModel>();
        services.AddTransient<DashboardPage>();

        return services;
    }
}
