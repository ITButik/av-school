using AvSchool.Data.Services;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Students;

public class StudentServiceTests
{
    /// <summary>The logged-in user must actually exist in the test database, since AuditLog.UserId is a
    /// real foreign key — audit logging isn't optional side-plumbing here, it's exercised on every
    /// mutating call.</summary>
    private static async Task<(StudentService service, SqliteTestDatabase db, CurrentUserService currentUser)> BuildServiceAsync(UserRole role = UserRole.Clerk)
    {
        var testDb = new SqliteTestDatabase();
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();

        await using (var db = testDb.CreateContext())
        {
            var user = TestEntities.User(username: $"user_{Guid.NewGuid():N}", role: role);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            currentUser.SetCurrentUser(user);
        }

        var permissions = new PermissionService(currentUser);
        var auditLog = new AuditLogService(factory, currentUser, new SystemClock());
        var service = new StudentService(factory, permissions, auditLog);
        return (service, testDb, currentUser);
    }


    private static AdmissionRequest MinimalAdmission(int yearId, int classGradeId, string firstName = "Ananya", string lastName = "Sharma") => new(
        firstName, lastName, new DateOnly(2015, 3, 14), Gender.Female, "O+", null, StudentCategory.General, null,
        null, null, null,
        "Suresh Sharma", "+91 90000 00000", null, null, null, null, null, null, null, null,
        yearId, classGradeId, null, "12", new DateOnly(2025, 4, 10),
        false, []);

    [Fact]
    public async Task Admission_creates_student_academic_record_and_durable_admission_number()
    {
        var (service, testDb, _) = await BuildServiceAsync();
        int yearId, classId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            db.AddRange(year, classGrade);
            await db.SaveChangesAsync();
            db.AdmissionNumberSequenceCounters.Add(new AdmissionNumberSequenceCounter { AcademicYearId = year.Id, LastAdmissionNumber = 0 });
            await db.SaveChangesAsync();
            yearId = year.Id; classId = classGrade.Id;
        }

        var student1 = await service.AdmitAsync(MinimalAdmission(yearId, classId, "Ananya", "Sharma"));
        var student2 = await service.AdmitAsync(MinimalAdmission(yearId, classId, "Rohan", "Mehta"));

        Assert.Equal($"STU-2025-001", student1.AdmissionNumber);
        Assert.Equal($"STU-2025-002", student2.AdmissionNumber);

        await using var db2 = testDb.CreateContext();
        var record = await db2.StudentAcademicRecords.SingleAsync(r => r.StudentId == student1.Id);
        Assert.Equal(classId, record.ClassGradeId);
        Assert.Equal("12", record.RollNumber);
    }

    [Fact]
    public async Task Admission_creates_fee_assignments_for_the_requested_categories()
    {
        var (service, testDb, _) = await BuildServiceAsync();
        int yearId, classId, tuitionCategoryId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            var tuition = TestEntities.FeeCategory("Tuition Fee");
            db.AddRange(year, classGrade, tuition);
            await db.SaveChangesAsync();
            db.AdmissionNumberSequenceCounters.Add(new AdmissionNumberSequenceCounter { AcademicYearId = year.Id, LastAdmissionNumber = 0 });
            await db.SaveChangesAsync();
            yearId = year.Id; classId = classGrade.Id; tuitionCategoryId = tuition.Id;
        }

        var request = MinimalAdmission(yearId, classId) with
        {
            FeeAssignments = [new AdmissionFeeAssignment(tuitionCategoryId, 3200m)]
        };
        var student = await service.AdmitAsync(request);

        await using var db2 = testDb.CreateContext();
        var assignment = await db2.StudentFeeAssignments.SingleAsync(f => f.StudentId == student.Id);
        Assert.Equal(3200m, assignment.MonthlyAmount);
        Assert.Equal(tuitionCategoryId, assignment.FeeCategoryId);
    }

    [Fact]
    public async Task Deactivate_reactivate_and_issue_tc_update_status_without_deleting_history()
    {
        var (service, testDb, _) = await BuildServiceAsync();
        int studentId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var student = TestEntities.Student(year);
            db.AddRange(year, student);
            await db.SaveChangesAsync();
            studentId = student.Id;
        }

        await service.DeactivateAsync(studentId);
        Assert.False((await service.GetDetailAsync(studentId))!.IsActive);

        await service.ReactivateAsync(studentId);
        Assert.True((await service.GetDetailAsync(studentId))!.IsActive);

        var tcDate = new DateOnly(2026, 3, 31);
        await service.IssueTcAsync(studentId, tcDate);
        var afterTc = await service.GetDetailAsync(studentId);
        Assert.False(afterTc!.IsActive);
        Assert.Equal(tcDate, afterTc.TcIssuedDate);
    }

    [Fact]
    public async Task Class_promotion_inserts_a_new_record_for_the_new_year_and_preserves_the_old_one()
    {
        var (service, testDb, _) = await BuildServiceAsync();
        int studentId, fromYearId, toYearId, fromClassId, toClassId;
        await using (var db = testDb.CreateContext())
        {
            var fromYear = TestEntities.AcademicYear("2025-26");
            var toYear = TestEntities.AcademicYear("2026-27");
            var fromClass = TestEntities.ClassGrade(fromYear, "Class VI");
            var toClass = TestEntities.ClassGrade(toYear, "Class VII");
            var student = TestEntities.Student(fromYear);
            db.AddRange(fromYear, toYear, fromClass, toClass, student);
            await db.SaveChangesAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord
            {
                StudentId = student.Id, AcademicYearId = fromYear.Id, ClassGradeId = fromClass.Id, RollNumber = "5"
            });
            await db.SaveChangesAsync();

            studentId = student.Id; fromYearId = fromYear.Id; toYearId = toYear.Id;
            fromClassId = fromClass.Id; toClassId = toClass.Id;
        }

        await service.PromoteClassAsync([studentId], toYearId, toClassId, null);

        await using var db2 = testDb.CreateContext();
        var records = await db2.StudentAcademicRecords.Where(r => r.StudentId == studentId).ToListAsync();
        Assert.Equal(2, records.Count);
        Assert.Contains(records, r => r.AcademicYearId == fromYearId && r.ClassGradeId == fromClassId);
        Assert.Contains(records, r => r.AcademicYearId == toYearId && r.ClassGradeId == toClassId && r.RollNumber == "5");
    }

    [Fact]
    public async Task Clerk_role_can_admit_students_but_warden_cannot()
    {
        var (service, testDb, currentUser) = await BuildServiceAsync(UserRole.Clerk);
        int yearId, classId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            db.AddRange(year, classGrade);
            await db.SaveChangesAsync();
            db.AdmissionNumberSequenceCounters.Add(new AdmissionNumberSequenceCounter { AcademicYearId = year.Id, LastAdmissionNumber = 0 });
            await db.SaveChangesAsync();
            yearId = year.Id; classId = classGrade.Id;
        }

        await service.AdmitAsync(MinimalAdmission(yearId, classId)); // Clerk: should not throw

        currentUser.SetCurrentUser(TestEntities.User(role: UserRole.Warden));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AdmitAsync(MinimalAdmission(yearId, classId, "Priya", "Nair")));
    }
}
