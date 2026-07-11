using AvSchool.App.ViewModels;
using AvSchool.App.Views.Backup;
using AvSchool.App.Views.Dashboard;
using AvSchool.App.Views.Fees;
using AvSchool.App.Views.Hostel;
using AvSchool.App.Views.More;
using AvSchool.App.Views.Onboarding;
using AvSchool.App.Views.Reports;
using AvSchool.App.Views.Settings;
using AvSchool.App.Views.Students;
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

        services.AddTransient<FeeStructureViewModel>();
        services.AddTransient<FeeStructurePage>();
        services.AddTransient<FeeCategoryRatesViewModel>();
        services.AddTransient<FeeCategoryRatesPage>();

        services.AddTransient<StudentListViewModel>();
        services.AddTransient<StudentListPage>();
        services.AddTransient<StudentDetailViewModel>();
        services.AddTransient<StudentDetailPage>();
        services.AddTransient<StudentEditViewModel>();
        services.AddTransient<StudentEditPage>();
        services.AddTransient<AdmissionViewModel>();
        services.AddTransient<AdmissionPage>();
        services.AddTransient<AdmissionSummaryViewModel>();
        services.AddTransient<AdmissionSummaryPage>();
        services.AddTransient<ClassPromotionViewModel>();
        services.AddTransient<ClassPromotionPage>();

        services.AddTransient<FeesHomeViewModel>();
        services.AddTransient<FeesHomePage>();
        services.AddTransient<FeeCollectionSearchViewModel>();
        services.AddTransient<FeeCollectionSearchPage>();
        services.AddTransient<FeeCollectionViewModel>();
        services.AddTransient<FeeCollectionPage>();
        services.AddTransient<ReceiptViewModel>();
        services.AddTransient<ReceiptPage>();
        services.AddTransient<RecentReceiptsViewModel>();
        services.AddTransient<RecentReceiptsPage>();

        services.AddTransient<HostelHomeViewModel>();
        services.AddTransient<HostelHomePage>();
        services.AddTransient<RoomListViewModel>();
        services.AddTransient<RoomListPage>();
        services.AddTransient<RoomEditViewModel>();
        services.AddTransient<RoomEditPage>();
        services.AddTransient<HostelAllotmentSearchViewModel>();
        services.AddTransient<HostelAllotmentSearchPage>();
        services.AddTransient<HostelAllotmentViewModel>();
        services.AddTransient<HostelAllotmentPage>();

        services.AddTransient<ReportsHomeViewModel>();
        services.AddTransient<ReportsHomePage>();
        services.AddTransient<StudentListReportViewModel>();
        services.AddTransient<StudentListReportPage>();
        services.AddTransient<FeeCollectionReportViewModel>();
        services.AddTransient<FeeCollectionReportPage>();
        services.AddTransient<PendingFeesReportViewModel>();
        services.AddTransient<PendingFeesReportPage>();
        services.AddTransient<RoomOccupancyReportViewModel>();
        services.AddTransient<RoomOccupancyReportPage>();
        services.AddTransient<HostelAllotmentsReportViewModel>();
        services.AddTransient<HostelAllotmentsReportPage>();

        services.AddTransient<BackupRestoreViewModel>();
        services.AddTransient<BackupRestorePage>();

        return services;
    }
}
