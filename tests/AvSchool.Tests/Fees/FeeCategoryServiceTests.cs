using AvSchool.Data.Services;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Fees;

public class FeeCategoryServiceTests
{
    private static FeeCategoryService BuildService(SqliteTestDatabase testDb)
    {
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();
        currentUser.SetCurrentUser(TestEntities.User(role: Domain.Enums.UserRole.Admin));
        var permissions = new PermissionService(currentUser);
        return new FeeCategoryService(factory, permissions);
    }

    [Fact]
    public async Task Deletes_a_category_with_no_student_assignments_and_removes_its_rate_rows()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int categoryId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var category = TestEntities.FeeCategory("Annual Day Fund");
            db.AddRange(year, category);
            await db.SaveChangesAsync();
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = category.Id, AcademicYearId = year.Id, Amount = 500m, DueDayOfMonth = 10 });
            await db.SaveChangesAsync();
            categoryId = category.Id;
        }

        await service.DeleteAsync(categoryId);

        await using var verifyDb = testDb.CreateContext();
        Assert.False(await verifyDb.FeeCategories.AnyAsync(c => c.Id == categoryId));
        Assert.False(await verifyDb.FeeStructures.AnyAsync(f => f.FeeCategoryId == categoryId));
    }

    [Fact]
    public async Task Rejects_deleting_a_category_already_assigned_to_a_student()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int categoryId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var category = TestEntities.FeeCategory("Tuition Fee");
            var student = TestEntities.Student(year);
            db.AddRange(year, category, student);
            await db.SaveChangesAsync();

            db.StudentFeeAssignments.Add(new StudentFeeAssignment { StudentId = student.Id, AcademicYearId = year.Id, FeeCategoryId = category.Id, MonthlyAmount = 3000m });
            await db.SaveChangesAsync();
            categoryId = category.Id;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteAsync(categoryId));

        await using var verifyDb = testDb.CreateContext();
        Assert.True(await verifyDb.FeeCategories.AnyAsync(c => c.Id == categoryId));
    }
}
