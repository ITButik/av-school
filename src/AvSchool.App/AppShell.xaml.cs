using AvSchool.App.Views;
using AvSchool.App.Views.Dashboard;
using AvSchool.App.Views.Onboarding;
using AvSchool.Domain.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace AvSchool.App;

public partial class AppShell : Shell
{
    private readonly ICurrentUserService _currentUserService;

    public AppShell(IServiceProvider services, ICurrentUserService currentUserService)
    {
        InitializeComponent();
        _currentUserService = currentUserService;

        Items.Add(new ShellContent
        {
            Route = Routes.Login,
            ContentTemplate = new DataTemplate(() => services.GetRequiredService<LoginPage>())
        });

        var tabBar = new TabBar();
        tabBar.Items.Add(BuildTab("Home", Routes.Dashboard, () => services.GetRequiredService<DashboardPage>()));
        tabBar.Items.Add(BuildTab("Students", Routes.Students, () => new PlaceholderPage()));
        tabBar.Items.Add(BuildTab("Fees", Routes.Fees, () => new PlaceholderPage()));
        tabBar.Items.Add(BuildTab("Hostel", Routes.Hostel, () => new PlaceholderPage()));
        tabBar.Items.Add(BuildTab("More", Routes.More, () => new PlaceholderPage()));
        Items.Add(tabBar);

        Navigating += OnShellNavigating;
    }

    private static Tab BuildTab(string title, string route, Func<Page> pageFactory)
    {
        var tab = new Tab { Title = title };
        tab.Items.Add(new ShellContent
        {
            Route = route,
            ContentTemplate = new DataTemplate(() =>
            {
                var page = pageFactory();
                page.Title = title;
                return page;
            })
        });
        return tab;
    }

    /// <summary>Defense-in-depth login gate (FR-49): even if a tab is tapped directly, any route other
    /// than Login requires a logged-in user. Per-role route restrictions are layered on top of this as
    /// feature modules are built.</summary>
    private async void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        var target = e.Target.Location.OriginalString;
        if (target.Contains(Routes.Login, StringComparison.OrdinalIgnoreCase)) return;
        if (_currentUserService.IsLoggedIn) return;

        e.Cancel();
        await GoToAsync($"//{Routes.Login}");
    }
}
