using AvSchool.Data.Services;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Fees;

public class FeeStructureServiceTests
{
    private static FeeStructureService BuildService(SqliteTestDatabase testDb)
    {
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();
        currentUser.SetCurrentUser(TestEntities.User(role: Domain.Enums.UserRole.Admin));
        var permissions = new PermissionService(currentUser);
        return new FeeStructureService(factory, permissions);
    }

    [Fact]
    public async Task Applicable_rate_falls_back_from_class_specific_to_all_classes_to_null()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int yearId, categoryId, classAId, classBId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var category = TestEntities.FeeCategory();
            var classA = TestEntities.ClassGrade(year, "Class VI");
            var classB = TestEntities.ClassGrade(year, "Class VII");
            db.AddRange(year, category, classA, classB);
            await db.SaveChangesAsync();
            yearId = year.Id; categoryId = category.Id; classAId = classA.Id; classBId = classB.Id;
        }

        // No rate configured yet.
        Assert.Null(await service.GetApplicableRateAsync(categoryId, yearId, classAId));

        // All-classes rate applies to both classes.
        await service.SetRateAsync(categoryId, yearId, null, 1000m, 10);
        Assert.Equal(1000m, await service.GetApplicableRateAsync(categoryId, yearId, classAId));
        Assert.Equal(1000m, await service.GetApplicableRateAsync(categoryId, yearId, classBId));

        // Class-specific override takes precedence for that class only.
        await service.SetRateAsync(categoryId, yearId, classAId, 1500m, 10);
        Assert.Equal(1500m, await service.GetApplicableRateAsync(categoryId, yearId, classAId));
        Assert.Equal(1000m, await service.GetApplicableRateAsync(categoryId, yearId, classBId));
    }

    [Fact]
    public async Task Locks_after_any_payment_for_all_classes_under_that_category_and_year()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int yearId, categoryId, otherCategoryId, studentId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var category = TestEntities.FeeCategory("Tuition Fee");
            var otherCategory = TestEntities.FeeCategory("Miscellaneous");
            var student = TestEntities.Student(year);
            db.AddRange(year, category, otherCategory, student);
            await db.SaveChangesAsync();
            yearId = year.Id; categoryId = category.Id; otherCategoryId = otherCategory.Id; studentId = student.Id;
        }

        Assert.False(await service.IsLockedAsync(categoryId, yearId));
        await service.SetRateAsync(categoryId, yearId, null, 1000m, 10); // should succeed while unlocked

        await using (var db = testDb.CreateContext())
        {
            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = studentId,
                AcademicYearId = yearId,
                FeeCategoryId = categoryId,
                DueDate = new DateOnly(2025, 5, 10),
                AmountDue = 1000m,
                AmountPaid = 1000m
            });
            await db.SaveChangesAsync();
        }

        Assert.True(await service.IsLockedAsync(categoryId, yearId));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetRateAsync(categoryId, yearId, null, 1200m, 10));

        // An unrelated category in the same year is unaffected.
        Assert.False(await service.IsLockedAsync(otherCategoryId, yearId));
    }

    [Fact]
    public async Task Delete_rate_removes_the_row_and_is_blocked_once_locked()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int yearId, categoryId, studentId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var category = TestEntities.FeeCategory();
            var student = TestEntities.Student(year);
            db.AddRange(year, category, student);
            await db.SaveChangesAsync();
            yearId = year.Id; categoryId = category.Id; studentId = student.Id;
        }

        await service.SetRateAsync(categoryId, yearId, null, 1000m, 10);
        Assert.Equal(1000m, await service.GetApplicableRateAsync(categoryId, yearId, classGradeId: 999));

        await service.DeleteRateAsync(categoryId, yearId, null);
        Assert.Null(await service.GetApplicableRateAsync(categoryId, yearId, classGradeId: 999));

        // Once locked, deletion (like editing) must be blocked.
        await service.SetRateAsync(categoryId, yearId, null, 1000m, 10);
        await using (var db = testDb.CreateContext())
        {
            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = studentId, AcademicYearId = yearId, FeeCategoryId = categoryId,
                DueDate = new DateOnly(2025, 5, 10), AmountDue = 1000m, AmountPaid = 1000m
            });
            await db.SaveChangesAsync();
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteRateAsync(categoryId, yearId, null));
    }

    [Fact]
    public async Task Copy_forward_skips_categories_that_already_have_a_rate_and_matches_classes_by_name()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int fromYearId, toYearId, tuitionId, miscId;
        await using (var db = testDb.CreateContext())
        {
            var fromYear = TestEntities.AcademicYear("2025-26");
            var toYear = TestEntities.AcademicYear("2026-27");
            var fromClass = TestEntities.ClassGrade(fromYear, "Class VI");
            var toClass = TestEntities.ClassGrade(toYear, "Class VI"); // same name, different year/row
            var tuition = TestEntities.FeeCategory("Tuition Fee");
            var misc = TestEntities.FeeCategory("Miscellaneous");
            db.AddRange(fromYear, toYear, fromClass, toClass, tuition, misc);
            await db.SaveChangesAsync();

            // Tuition: class-specific rate in the source year.
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = tuition.Id, AcademicYearId = fromYear.Id, ClassGradeId = fromClass.Id, Amount = 3200m, DueDayOfMonth = 10, IsActive = true });
            // Misc: all-classes rate in the source year.
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = misc.Id, AcademicYearId = fromYear.Id, ClassGradeId = null, Amount = 500m, DueDayOfMonth = 15, IsActive = true });
            // Misc already has a rate in the destination year — must not be overwritten.
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = misc.Id, AcademicYearId = toYear.Id, ClassGradeId = null, Amount = 999m, DueDayOfMonth = 1, IsActive = true });
            await db.SaveChangesAsync();

            fromYearId = fromYear.Id; toYearId = toYear.Id; tuitionId = tuition.Id; miscId = misc.Id;
        }

        var copied = await service.CopyFromYearAsync(fromYearId, toYearId);
        Assert.Equal(1, copied); // only Tuition's class-specific rate was copied

        var destinationRates = await service.GetForYearAsync(toYearId);
        var tuitionRate = Assert.Single(destinationRates, r => r.FeeCategoryId == tuitionId);
        Assert.Equal(3200m, tuitionRate.Amount);

        var miscRate = Assert.Single(destinationRates, r => r.FeeCategoryId == miscId);
        Assert.Equal(999m, miscRate.Amount); // untouched
    }
}
