using AvSchool.Data.Auth;
using AvSchool.Data.BackupRestore;
using AvSchool.Data.Services;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AvSchool.Data.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAvSchoolData(this IServiceCollection services, string dbPath)
    {
        services.AddSingleton(new AvSchoolDataPaths { DatabasePath = dbPath });
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPermissionService, PermissionService>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IAuditLogService, AuditLogService>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IUserManagementService, UserManagementService>();
        services.AddSingleton<IBackupRestoreService, SqliteBackupService>();
        services.AddSingleton<ISetupService, SetupService>();
        services.AddSingleton<ISchoolProfileService, SchoolProfileService>();
        services.AddSingleton<IAcademicYearService, AcademicYearService>();
        services.AddSingleton<IClassSectionService, ClassSectionService>();
        services.AddSingleton<IFeeCategoryService, FeeCategoryService>();
        services.AddSingleton<IFeeStructureService, FeeStructureService>();
        services.AddSingleton<IStudentService, StudentService>();
        services.AddSingleton<IFeeCollectionService, FeeCollectionService>();
        services.AddSingleton<IRoomService, RoomService>();
        services.AddSingleton<IHostelAllotmentService, HostelAllotmentService>();
        services.AddSingleton<IReportService, ReportService>();

        return services;
    }
}
