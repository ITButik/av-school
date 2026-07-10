using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AvSchool.Data.Services;

public class ClassSectionService : IClassSectionService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly IPermissionService _permissionService;

    public ClassSectionService(IDbContextFactory<AppDbContext> contextFactory, IPermissionService permissionService)
    {
        _contextFactory = contextFactory;
        _permissionService = permissionService;
    }

    public async Task<List<ClassGrade>> GetClassesAsync(int academicYearId)
    {
        await using var db = await _contextFactory.CreateDbContextAsync();
        return await db.ClassGrades
            .Include(c => c.Sections)
            .Where(c => c.AcademicYearId == academicYearId)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
    }

    public async Task<ClassGrade> AddClassAsync(int academicYearId, string name)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var maxSortOrder = await db.ClassGrades
            .Where(c => c.AcademicYearId == academicYearId)
            .Select(c => (int?)c.SortOrder)
            .MaxAsync() ?? -1;

        var classGrade = new ClassGrade { AcademicYearId = academicYearId, Name = name, SortOrder = maxSortOrder + 1 };
        db.ClassGrades.Add(classGrade);
        await db.SaveChangesAsync();
        return classGrade;
    }

    public async Task RenameClassAsync(int classGradeId, string name)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var classGrade = await db.ClassGrades.FindAsync(classGradeId) ?? throw new InvalidOperationException("Class not found.");
        classGrade.Name = name;
        await db.SaveChangesAsync();
    }

    public async Task DeleteClassAsync(int classGradeId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var classGrade = await db.ClassGrades.Include(c => c.Sections).FirstOrDefaultAsync(c => c.Id == classGradeId)
            ?? throw new InvalidOperationException("Class not found.");

        if (await db.StudentAcademicRecords.AnyAsync(r => r.ClassGradeId == classGradeId))
            throw new InvalidOperationException("This class has students on record (in this or a past year) and can't be deleted.");

        db.Sections.RemoveRange(classGrade.Sections);
        db.ClassGrades.Remove(classGrade);
        await db.SaveChangesAsync();
    }

    public async Task<Section> AddSectionAsync(int classGradeId, string name)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var section = new Section { ClassGradeId = classGradeId, Name = name };
        db.Sections.Add(section);
        await db.SaveChangesAsync();
        return section;
    }

    public async Task RenameSectionAsync(int sectionId, string name)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var section = await db.Sections.FindAsync(sectionId) ?? throw new InvalidOperationException("Section not found.");
        section.Name = name;
        await db.SaveChangesAsync();
    }

    public async Task DeleteSectionAsync(int sectionId)
    {
        _permissionService.EnsureCurrentUserHasPermission(Permission.ManageSchoolSetup);

        await using var db = await _contextFactory.CreateDbContextAsync();
        var section = await db.Sections.FindAsync(sectionId) ?? throw new InvalidOperationException("Section not found.");

        if (await db.StudentAcademicRecords.AnyAsync(r => r.SectionId == sectionId))
            throw new InvalidOperationException("This section has students on record (in this or a past year) and can't be deleted.");

        db.Sections.Remove(section);
        await db.SaveChangesAsync();
    }
}
