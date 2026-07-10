using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class FeeStructureService : IFeeStructureService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public FeeStructureService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<List<FeeStructure>> GetForYearAsync(int academicYearId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.FeeStructures
            .Include(f => f.FeeCategory)
            .Include(f => f.ClassGrade)
            .Where(f => f.AcademicYearId == academicYearId)
            .OrderBy(f => f.FeeCategory.Name).ThenBy(f => f.ClassGrade == null ? 0 : f.ClassGrade.SortOrder)
            .ToListAsync();
    }

    public async Task SetRateAsync(int feeCategoryId, int academicYearId, int? classGradeId, decimal amount, int dueDayOfMonth)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageFeeStructure);

        if (await IsLockedAsync(feeCategoryId, academicYearId))
            throw new InvalidOperationException("This fee category already has payments recorded for this year and its rate can no longer be edited.");

        await using var db = await _contextFactory.CreateDbContextAsync();
        var existing = await db.FeeStructures.FirstOrDefaultAsync(f =>
            f.FeeCategoryId == feeCategoryId && f.AcademicYearId == academicYearId && f.ClassGradeId == classGradeId);

        if (existing is not null)
        {
            existing.Amount = amount;
            existing.DueDayOfMonth = dueDayOfMonth;
        }
        else
        {
            db.FeeStructures.Add(new FeeStructure
            {
                FeeCategoryId = feeCategoryId,
                AcademicYearId = academicYearId,
                ClassGradeId = classGradeId,
                Amount = amount,
                DueDayOfMonth = dueDayOfMonth,
                IsActive = true
            });
        }

        await db.SaveChangesAsync();
    }

    public async Task<bool> IsLockedAsync(int feeCategoryId, int academicYearId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.StudentFeeCharges.AnyAsync(c =>
            c.FeeCategoryId == feeCategoryId && c.AcademicYearId == academicYearId && c.AmountPaid > 0);
    }

    public async Task<decimal?> GetApplicableRateAsync(int feeCategoryId, int academicYearId, int classGradeId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();

        var classSpecific = await db.FeeStructures
            .Where(f => f.FeeCategoryId == feeCategoryId && f.AcademicYearId == academicYearId && f.ClassGradeId == classGradeId && f.IsActive)
            .Select(f => (decimal?)f.Amount)
            .FirstOrDefaultAsync();
        if (classSpecific is not null) return classSpecific;

        return await db.FeeStructures
            .Where(f => f.FeeCategoryId == feeCategoryId && f.AcademicYearId == academicYearId && f.ClassGradeId == null && f.IsActive)
            .Select(f => (decimal?)f.Amount)
            .FirstOrDefaultAsync();
    }

    public async Task DeleteRateAsync(int feeCategoryId, int academicYearId, int? classGradeId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageFeeStructure);

        if (await IsLockedAsync(feeCategoryId, academicYearId))
            throw new InvalidOperationException("This fee category already has payments recorded for this year and its rate can no longer be edited.");

        await using var db = await _contextFactory.CreateDbContextAsync();
        var existing = await db.FeeStructures.FirstOrDefaultAsync(f =>
            f.FeeCategoryId == feeCategoryId && f.AcademicYearId == academicYearId && f.ClassGradeId == classGradeId);
        if (existing is null) return;

        db.FeeStructures.Remove(existing);
        await db.SaveChangesAsync();
    }

    public async Task<int> CopyFromYearAsync(int fromAcademicYearId, int toAcademicYearId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageFeeStructure);

        await using var db = await _contextFactory.CreateDbContextAsync();

        var sourceRates = await db.FeeStructures.Where(f => f.AcademicYearId == fromAcademicYearId).ToListAsync();
        var existingDestinationKeys = await db.FeeStructures
            .Where(f => f.AcademicYearId == toAcademicYearId)
            .Select(f => new { f.FeeCategoryId, f.ClassGradeId })
            .ToListAsync();

        var copied = 0;
        foreach (var source in sourceRates)
        {
            if (existingDestinationKeys.Any(k => k.FeeCategoryId == source.FeeCategoryId && k.ClassGradeId == source.ClassGradeId))
                continue;

            // A class-specific rate only makes sense if that class also exists in the destination year
            // (ClassGrade rows are per-year, not shared) — carry forward the same class *name* instead.
            int? destinationClassGradeId = null;
            if (source.ClassGradeId is not null)
            {
                var sourceClassName = await db.ClassGrades.Where(c => c.Id == source.ClassGradeId).Select(c => c.Name).FirstOrDefaultAsync();
                destinationClassGradeId = await db.ClassGrades
                    .Where(c => c.AcademicYearId == toAcademicYearId && c.Name == sourceClassName)
                    .Select(c => (int?)c.Id)
                    .FirstOrDefaultAsync();
                if (destinationClassGradeId is null) continue; // no matching class in the destination year
            }

            db.FeeStructures.Add(new FeeStructure
            {
                FeeCategoryId = source.FeeCategoryId,
                AcademicYearId = toAcademicYearId,
                ClassGradeId = destinationClassGradeId,
                Amount = source.Amount,
                DueDayOfMonth = source.DueDayOfMonth,
                IsActive = source.IsActive
            });
            copied++;
        }

        await db.SaveChangesAsync();
        return copied;
    }
}
