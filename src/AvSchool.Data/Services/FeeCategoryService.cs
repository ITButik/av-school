using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class FeeCategoryService : IFeeCategoryService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public FeeCategoryService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<List<FeeCategory>> GetAllAsync()
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.FeeCategories.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<FeeCategory> CreateAsync(string name, FeeRecurrence recurrence, bool isHostelSpecific)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageFeeStructure);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var category = new FeeCategory { Name = name, Recurrence = recurrence, IsHostelSpecific = isHostelSpecific, IsActive = true };
        db.FeeCategories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    public async Task UpdateAsync(int feeCategoryId, string name, FeeRecurrence recurrence, bool isHostelSpecific, bool isActive)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageFeeStructure);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var category = await db.FeeCategories.FindAsync(feeCategoryId) ?? throw new InvalidOperationException("Fee category not found.");

        category.Name = name;
        category.Recurrence = recurrence;
        category.IsHostelSpecific = isHostelSpecific;
        category.IsActive = isActive;

        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int feeCategoryId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageFeeStructure);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var category = await db.FeeCategories.FindAsync(feeCategoryId) ?? throw new InvalidOperationException("Fee category not found.");

        var hasAssignments = await db.StudentFeeAssignments.AnyAsync(a => a.FeeCategoryId == feeCategoryId);
        var hasCharges = await db.StudentFeeCharges.AnyAsync(c => c.FeeCategoryId == feeCategoryId);
        if (hasAssignments || hasCharges)
            throw new InvalidOperationException("This category has been assigned to students and can't be deleted.");

        var rates = await db.FeeStructures.Where(f => f.FeeCategoryId == feeCategoryId).ToListAsync();
        db.FeeStructures.RemoveRange(rates);
        db.FeeCategories.Remove(category);
        await db.SaveChangesAsync();
    }
}
