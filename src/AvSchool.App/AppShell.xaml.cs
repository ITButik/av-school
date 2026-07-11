using AvSchool.App.Views;
using AvSchool.App.Views.Dashboard;
using AvSchool.App.Views.Fees;
using AvSchool.App.Views.Hostel;
using AvSchool.App.Views.More;
using AvSchool.App.Views.Backup;
using AvSchool.App.Views.Onboarding;
using AvSchool.App.Views.Reports;
using AvSchool.App.Views.Settings;
using AvSchool.App.Views.Students;
using AvSchool.Domain.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace AvSchool.App;

public partial class AppShell : Shell
{
    private readonly ICurrentUserService _currentUserService;

    public AppShell(IServiceProvider services, ICurrentUserService currentUserService, ISetupService setupService)
    {
        InitializeComponent();
        _currentUserService = currentUserService;

        // One-time, fast local-DB check done synchronously at startup, before the first page renders,
        // so the correct initial screen (Setup vs Login) is the FIRST item added to Shell.
        var isFirstRun = setupService.IsFirstRunAsync().GetAwaiter().GetResult();

        var setupContent = new ShellContent
        {
            Route = Routes.Setup,
            ContentTemplate = new DataTemplate(() => services.GetRequiredService<WelcomeSetupPage>())
        };
        var loginContent = new ShellContent
        {
            Route = Routes.Login,
            ContentTemplate = new DataTemplate(() => services.GetRequiredService<LoginPage>())
        };

        if (isFirstRun)
        {
            Items.Add(setupContent);
            Items.Add(loginContent);
        }
        else
        {
            Items.Add(loginContent);
            Items.Add(setupContent);
        }

        var tabBar = new TabBar();
        tabBar.Items.Add(BuildTab("Home", Routes.Dashboard, () => services.GetRequiredService<DashboardPage>(), "icon_home.svg"));
        tabBar.Items.Add(BuildTab("Students", Routes.Students, () => services.GetRequiredService<StudentListPage>(), "icon_students.svg"));
        tabBar.Items.Add(BuildTab("Fees", Routes.Fees, () => services.GetRequiredService<FeesHomePage>(), "icon_fees.svg"));
        tabBar.Items.Add(BuildTab("Hostel", Routes.Hostel, () => services.GetRequiredService<HostelHomePage>(), "icon_hostel.svg"));
        tabBar.Items.Add(BuildTab("More", Routes.More, () => services.GetRequiredService<MorePage>(), "icon_more.svg"));
        Items.Add(tabBar);

        Routing.RegisterRoute(Routes.SchoolSettings, typeof(SchoolSettingsPage));
        Routing.RegisterRoute(Routes.FeeStructure, typeof(FeeStructurePage));
        Routing.RegisterRoute(Routes.FeeCategoryRates, typeof(FeeCategoryRatesPage));
        Routing.RegisterRoute(Routes.StudentDetail, typeof(StudentDetailPage));
        Routing.RegisterRoute(Routes.StudentEdit, typeof(StudentEditPage));
        Routing.RegisterRoute(Routes.Admission, typeof(AdmissionPage));
        Routing.RegisterRoute(Routes.AdmissionSummary, typeof(AdmissionSummaryPage));
        Routing.RegisterRoute(Routes.ClassPromotion, typeof(ClassPromotionPage));
        Routing.RegisterRoute(Routes.FeeCollectionSearch, typeof(FeeCollectionSearchPage));
        Routing.RegisterRoute(Routes.FeeCollection, typeof(FeeCollectionPage));
        Routing.RegisterRoute(Routes.Receipt, typeof(ReceiptPage));
        Routing.RegisterRoute(Routes.RecentReceipts, typeof(RecentReceiptsPage));
        Routing.RegisterRoute(Routes.RoomList, typeof(RoomListPage));
        Routing.RegisterRoute(Routes.RoomEdit, typeof(RoomEditPage));
        Routing.RegisterRoute(Routes.HostelAllotmentSearch, typeof(HostelAllotmentSearchPage));
        Routing.RegisterRoute(Routes.HostelAllotment, typeof(HostelAllotmentPage));
        Routing.RegisterRoute(Routes.ReportsHome, typeof(ReportsHomePage));
        Routing.RegisterRoute(Routes.StudentListReport, typeof(StudentListReportPage));
        Routing.RegisterRoute(Routes.FeeCollectionReport, typeof(FeeCollectionReportPage));
        Routing.RegisterRoute(Routes.PendingFeesReport, typeof(PendingFeesReportPage));
        Routing.RegisterRoute(Routes.RoomOccupancyReport, typeof(RoomOccupancyReportPage));
        Routing.RegisterRoute(Routes.HostelAllotmentsReport, typeof(HostelAllotmentsReportPage));
        Routing.RegisterRoute(Routes.BackupRestore, typeof(BackupRestorePage));

        Navigating += OnShellNavigating;
    }

    private static Tab BuildTab(string title, string route, Func<Page> pageFactory, string icon)
    {
        var tab = new Tab { Title = title, Icon = ImageSource.FromFile(icon) };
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

    /// <summary>Defense-in-depth login gate (FR-49): any route other than Setup/Login requires a
    /// logged-in user. Per-role route restrictions are layered on top of this as feature modules are
    /// built.</summary>
    private async void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        var target = e.Target.Location.OriginalString;
        if (target.Contains(Routes.Login, StringComparison.OrdinalIgnoreCase)) return;
        if (target.Contains(Routes.Setup, StringComparison.OrdinalIgnoreCase)) return;
        if (_currentUserService.IsLoggedIn) return;

        e.Cancel();
        await GoToAsync($"//{Routes.Login}");
    }
}
