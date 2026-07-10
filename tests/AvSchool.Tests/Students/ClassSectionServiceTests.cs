using AvSchool.Data.Services;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Students;

public class ClassSectionServiceTests
{
    private static ClassSectionService BuildService(SqliteTestDatabase testDb)
    {
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();
        currentUser.SetCurrentUser(TestEntities.User(role: Domain.Enums.UserRole.Admin));
        var permissions = new PermissionService(currentUser);
        return new ClassSectionService(factory, permissions);
    }

    [Fact]
    public async Task Deletes_a_class_with_no_students()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int classId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            db.AddRange(year, classGrade);
            await db.SaveChangesAsync();
            classId = classGrade.Id;
        }

        await service.DeleteClassAsync(classId);

        await using var verifyDb = testDb.CreateContext();
        Assert.False(await verifyDb.ClassGrades.AnyAsync(c => c.Id == classId));
    }

    [Fact]
    public async Task Rejects_deleting_a_class_with_students_on_record()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int classId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            var student = TestEntities.Student(year);
            db.AddRange(year, classGrade, student);
            await db.SaveChangesAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id });
            await db.SaveChangesAsync();
            classId = classGrade.Id;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteClassAsync(classId));

        await using var verifyDb = testDb.CreateContext();
        Assert.True(await verifyDb.ClassGrades.AnyAsync(c => c.Id == classId));
    }

    [Fact]
    public async Task Rejects_deleting_a_section_with_students_on_record()
    {
        using var testDb = new SqliteTestDatabase();
        var service = BuildService(testDb);

        int sectionId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            var section = new Section { ClassGrade = classGrade, Name = "A" };
            var student = TestEntities.Student(year);
            db.AddRange(year, classGrade, section, student);
            await db.SaveChangesAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id, SectionId = section.Id });
            await db.SaveChangesAsync();
            sectionId = section.Id;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteSectionAsync(sectionId));
    }

    [Fact]
    public async Task Database_rejects_a_second_academic_record_for_the_same_student_and_year()
    {
        using var testDb = new SqliteTestDatabase();
        await using var db = testDb.CreateContext();

        var year = TestEntities.AcademicYear();
        var classA = TestEntities.ClassGrade(year, "Class I");
        var classB = TestEntities.ClassGrade(year, "Class II");
        var student = TestEntities.Student(year);
        db.AddRange(year, classA, classB, student);
        await db.SaveChangesAsync();

        db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classA.Id });
        await db.SaveChangesAsync();

        db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classB.Id });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
