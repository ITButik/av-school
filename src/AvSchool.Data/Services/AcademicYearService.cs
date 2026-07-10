using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class AcademicYearService : IAcademicYearService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public AcademicYearService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<AcademicYear?> GetCurrentAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.AcademicYears.FirstOrDefaultAsync(y => y.IsCurrent);
    }

    public async Task<List<AcademicYear>> GetAllAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.AcademicYears.OrderByDescending(y => y.StartDate).ToListAsync();
    }

    public async Task<AcademicYear> CreateAsync(string name, DateOnly start, DateOnly end, bool setCurrent)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (setCurrent)
        {
            await db.AcademicYears.Where(y => y.IsCurrent).ExecuteUpdateAsync(s => s.SetProperty(y => y.IsCurrent, false));
        }

        var year = new AcademicYear { Name = name, StartDate = start, EndDate = end, IsCurrent = setCurrent };
        db.AcademicYears.Add(year);
        await db.SaveChangesAsync();

        db.ReceiptSequenceCounters.Add(new ReceiptSequenceCounter { AcademicYearId = year.Id, LastReceiptNumber = 0 });
        db.AdmissionNumberSequenceCounters.Add(new AdmissionNumberSequenceCounter { AcademicYearId = year.Id, LastAdmissionNumber = 0 });
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
        return year;
    }

    public async Task SetCurrentAsync(int academicYearId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        await db.AcademicYears.Where(y => y.IsCurrent).ExecuteUpdateAsync(s => s.SetProperty(y => y.IsCurrent, false));
        await db.AcademicYears.Where(y => y.Id == academicYearId).ExecuteUpdateAsync(s => s.SetProperty(y => y.IsCurrent, true));

        await transaction.CommitAsync();
    }
}
