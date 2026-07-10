using AvSchool.Data.Services;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Reports;

public class ReportServiceTests
{
    private static async Task<ReportService> BuildServiceAsync(SqliteTestDatabase testDb)
    {
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();

        User admin;
        await using (var db = testDb.CreateContext())
        {
            admin = TestEntities.User(username: $"admin_{Guid.NewGuid():N}", role: UserRole.Admin);
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
        currentUser.SetCurrentUser(admin);

        var permissions = new PermissionService(currentUser);
        return new ReportService(factory, permissions);
    }

    [Fact]
    public async Task Student_list_report_splits_hostellers_and_day_scholars_and_honors_class_filter()
    {
        using var testDb = new SqliteTestDatabase();
        int yearId, classAId, classBId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classA = TestEntities.ClassGrade(year, "Class VI");
            var classB = TestEntities.ClassGrade(year, "Class VII", sortOrder: 1);
            db.AddRange(year, classA, classB);
            await db.SaveChangesAsync();

            var hosteller = TestEntities.Student(year, "STU-2025-001");
            hosteller.IsHostelResident = true;
            var dayScholar = TestEntities.Student(year, "STU-2025-002");
            dayScholar.IsHostelResident = false;
            db.AddRange(hosteller, dayScholar);
            await db.SaveChangesAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = hosteller.Id, AcademicYearId = year.Id, ClassGradeId = classA.Id });
            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = dayScholar.Id, AcademicYearId = year.Id, ClassGradeId = classB.Id });
            await db.SaveChangesAsync();

            yearId = year.Id; classAId = classA.Id; classBId = classB.Id;
        }

        var service = await BuildServiceAsync(testDb);

        var full = await service.GetStudentListReportAsync(yearId, null, null);
        Assert.Equal(2, full.Total);
        Assert.Equal(1, full.Hostellers);
        Assert.Equal(1, full.DayScholars);

        var filteredToClassA = await service.GetStudentListReportAsync(yearId, classAId, null);
        Assert.Equal(1, filteredToClassA.Total);
        Assert.Equal("STU-2025-001", filteredToClassA.Rows.Single().AdmissionNumber);

        var filteredToClassB = await service.GetStudentListReportAsync(yearId, classBId, null);
        Assert.Equal("STU-2025-002", filteredToClassB.Rows.Single().AdmissionNumber);
    }

    [Fact]
    public async Task Fee_collection_report_sums_payments_client_side_within_date_range()
    {
        // Regression path: aggregation must not rely on SUM() over decimal translated to SQL.
        using var testDb = new SqliteTestDatabase();
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();
        var clock = new FakeClock(new DateOnly(2025, 6, 20));

        User admin;
        int yearId, studentId, categoryId;
        await using (var db = testDb.CreateContext())
        {
            admin = TestEntities.User(role: UserRole.Admin);
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            var tuition = TestEntities.FeeCategory("Tuition Fee");
            db.AddRange(admin, year, classGrade, tuition);
            await db.SaveChangesAsync();

            var student = TestEntities.Student(year);
            db.Students.Add(student);
            await db.SaveChangesAsync();
            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id });
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = tuition.Id, AcademicYearId = year.Id, Amount = 1000m, DueDayOfMonth = 10, IsActive = true });
            db.ReceiptSequenceCounters.Add(new ReceiptSequenceCounter { AcademicYearId = year.Id, LastReceiptNumber = 0 });
            await db.SaveChangesAsync();

            yearId = year.Id; studentId = student.Id; categoryId = tuition.Id;
        }
        currentUser.SetCurrentUser(admin);

        var permissions = new PermissionService(currentUser);
        var auditLog = new AuditLogService(factory, currentUser, clock);
        var feeService = new FeeCollectionService(factory, permissions, auditLog, currentUser, clock);

        var charges = await feeService.GetOutstandingChargesAsync(studentId);
        var april = charges.Single(c => c.ChargeMonth == new DateOnly(2025, 4, 1));
        var may = charges.Single(c => c.ChargeMonth == new DateOnly(2025, 5, 1));

        await feeService.RecordPaymentAsync(new FeePaymentRequest(
            studentId, PaymentMode.Cash, null, null, null, null, new DateOnly(2025, 4, 15), [new FeePaymentLineRequest(april.Id, 1000m)]));
        await feeService.RecordPaymentAsync(new FeePaymentRequest(
            studentId, PaymentMode.Cash, null, null, null, null, new DateOnly(2025, 5, 15), [new FeePaymentLineRequest(may.Id, 1000m)]));

        var reportService = new ReportService(factory, permissions);

        var fullRange = await reportService.GetFeeCollectionReportAsync(new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31));
        Assert.Equal(2, fullRange.PaymentCount);
        Assert.Equal(2000m, fullRange.TotalCollected);

        var aprilOnly = await reportService.GetFeeCollectionReportAsync(new DateOnly(2025, 4, 1), new DateOnly(2025, 4, 30));
        Assert.Equal(1, aprilOnly.PaymentCount);
        Assert.Equal(1000m, aprilOnly.TotalCollected);
        Assert.Equal("Tuition Fee", aprilOnly.Rows.Single().FeeCategoryLabel);
    }

    [Fact]
    public async Task Pending_fees_report_splits_hostel_and_other_dues_and_excludes_future_and_waived_charges()
    {
        using var testDb = new SqliteTestDatabase();
        int yearId, classId, studentId;
        await using (var db = testDb.CreateContext())
        {
            var year = TestEntities.AcademicYear();
            var classGrade = TestEntities.ClassGrade(year);
            var tuition = TestEntities.FeeCategory("Tuition Fee", isHostelSpecific: false);
            var hostel = TestEntities.FeeCategory("Hostel Fee", isHostelSpecific: true);
            var student = TestEntities.Student(year);
            db.AddRange(year, classGrade, tuition, hostel, student);
            await db.SaveChangesAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id });

            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = student.Id, AcademicYearId = year.Id, FeeCategoryId = tuition.Id,
                DueDate = new DateOnly(2025, 5, 10), AmountDue = 1000m, AmountPaid = 300m
            });
            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = student.Id, AcademicYearId = year.Id, FeeCategoryId = hostel.Id,
                DueDate = new DateOnly(2025, 5, 10), AmountDue = 5500m, AmountPaid = 0m
            });
            // Not yet due as of the cutoff below — must be excluded.
            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = student.Id, AcademicYearId = year.Id, FeeCategoryId = tuition.Id,
                DueDate = new DateOnly(2025, 8, 10), AmountDue = 1000m, AmountPaid = 0m
            });
            // Waived — must be excluded.
            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = student.Id, AcademicYearId = year.Id, FeeCategoryId = tuition.Id,
                DueDate = new DateOnly(2025, 6, 10), AmountDue = 1000m, AmountPaid = 0m, IsWaived = true
            });
            await db.SaveChangesAsync();

            yearId = year.Id; classId = classGrade.Id; studentId = student.Id;
        }

        var service = await BuildServiceAsync(testDb);

        var report = await service.GetPendingFeesReportAsync(yearId, classId, null, new DateOnly(2025, 6, 30));

        var row = Assert.Single(report.Rows);
        Assert.Equal(700m, row.OtherDue); // 1000 - 300
        Assert.Equal(5500m, row.HostelDue);
        Assert.Equal(6200m, row.TotalDue);
        Assert.Equal(1, report.DefaulterCount);
        Assert.Equal(6200m, report.GrandTotalPending);
    }

    [Fact]
    public async Task Room_occupancy_report_computes_vacant_beds_and_occupant_names_with_floor_filter()
    {
        using var testDb = new SqliteTestDatabase();
        await using (var db = testDb.CreateContext())
        {
            var block = TestEntities.HostelBlock();
            var year = TestEntities.AcademicYear();
            var warden = TestEntities.User(role: UserRole.Warden);
            var floor1Room = TestEntities.Room(block, "101", bedCapacity: 2);
            var floor2Room = TestEntities.Room(block, "201", bedCapacity: 2);
            floor2Room.Floor = 2;
            var student = TestEntities.Student(year);
            student.FirstName = "Amit";
            db.AddRange(block, year, warden, floor1Room, floor2Room, student);
            await db.SaveChangesAsync();

            db.HostelAllotments.Add(new HostelAllotment
            {
                StudentId = student.Id, RoomId = floor1Room.Id, BedNumber = 1,
                AllotmentDate = new DateOnly(2025, 4, 15), CreatedByUserId = warden.Id
            });
            await db.SaveChangesAsync();
        }

        var service = await BuildServiceAsync(testDb);

        var all = await service.GetRoomOccupancyReportAsync(null);
        Assert.Equal(2, all.Rows.Count);
        Assert.Equal(4, all.TotalCapacity);
        Assert.Equal(1, all.TotalOccupied);

        var floor1Row = all.Rows.Single(r => r.RoomNumber == "101");
        Assert.Equal(1, floor1Row.Occupied);
        Assert.Equal(1, floor1Row.Vacant);
        Assert.Contains("Amit", floor1Row.OccupantNames.Single());

        var floor1Only = await service.GetRoomOccupancyReportAsync(1);
        Assert.Single(floor1Only.Rows);
        Assert.Equal("101", floor1Only.Rows.Single().RoomNumber);
    }

    [Fact]
    public async Task Hostel_allotments_report_excludes_vacated_and_honors_floor_filter()
    {
        using var testDb = new SqliteTestDatabase();
        await using (var db = testDb.CreateContext())
        {
            var block = TestEntities.HostelBlock();
            var year = TestEntities.AcademicYear();
            var warden = TestEntities.User(role: UserRole.Warden);
            var classGrade = TestEntities.ClassGrade(year);
            var room = TestEntities.Room(block, "101", bedCapacity: 2);
            var activeStudent = TestEntities.Student(year, "STU-2025-001");
            var vacatedStudent = TestEntities.Student(year, "STU-2025-002");
            db.AddRange(block, year, warden, classGrade, room, activeStudent, vacatedStudent);
            await db.SaveChangesAsync();

            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = activeStudent.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id });
            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = vacatedStudent.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id });

            db.HostelAllotments.Add(new HostelAllotment
            {
                StudentId = activeStudent.Id, RoomId = room.Id, BedNumber = 1,
                AllotmentDate = new DateOnly(2025, 4, 15), CreatedByUserId = warden.Id
            });
            db.HostelAllotments.Add(new HostelAllotment
            {
                StudentId = vacatedStudent.Id, RoomId = room.Id, BedNumber = 2,
                AllotmentDate = new DateOnly(2025, 4, 15), VacateDate = new DateOnly(2025, 6, 1), CreatedByUserId = warden.Id
            });
            await db.SaveChangesAsync();
        }

        var service = await BuildServiceAsync(testDb);

        var report = await service.GetHostelAllotmentsReportAsync(null);
        var row = Assert.Single(report.Rows);
        Assert.Equal("STU-2025-001", row.AdmissionNumber);
        Assert.Equal(1, report.TotalCount);

        var wrongFloor = await service.GetHostelAllotmentsReportAsync(2);
        Assert.Empty(wrongFloor.Rows);
    }
}
