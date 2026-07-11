using AvSchool.Data.Services;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Fees;

public class FeeCollectionServiceTests
{
    private static async Task<(FeeCollectionService service, FakeClock clock, User currentUser)> BuildServiceAsync(SqliteTestDatabase testDb, DateOnly today)
    {
        var factory = new SingleContextFactory(testDb);
        var clock = new FakeClock(today);
        var currentUser = new CurrentUserService();

        User adminUser;
        await using (var db = testDb.CreateContext())
        {
            adminUser = TestEntities.User(username: $"admin_{Guid.NewGuid():N}", role: UserRole.Admin);
            db.Users.Add(adminUser);
            await db.SaveChangesAsync();
        }
        currentUser.SetCurrentUser(adminUser);

        var permissions = new PermissionService(currentUser);
        var auditLog = new AuditLogService(factory, currentUser, clock);
        var service = new FeeCollectionService(factory, permissions, auditLog, currentUser, clock);
        return (service, clock, adminUser);
    }

    private record Fixture(int YearId, int ClassId, int StudentId, int TuitionCategoryId);

    private static async Task<Fixture> SeedBasicFixtureAsync(
        SqliteTestDatabase testDb, DateOnly yearStart, DateOnly yearEnd, DateOnly admissionDate,
        bool isHostelResident = false, decimal tuitionRate = 1000m, int dueDay = 10)
    {
        await using var db = testDb.CreateContext();

        var year = new AcademicYear { Name = "2025-26", StartDate = yearStart, EndDate = yearEnd, IsCurrent = true };
        var classGrade = TestEntities.ClassGrade(year, "Class VI");
        var tuition = TestEntities.FeeCategory("Tuition Fee", FeeRecurrence.Monthly, isHostelSpecific: false);
        db.AddRange(year, classGrade, tuition);
        await db.SaveChangesAsync();

        db.FeeStructures.Add(new FeeStructure { FeeCategoryId = tuition.Id, AcademicYearId = year.Id, ClassGradeId = null, Amount = tuitionRate, DueDayOfMonth = dueDay, IsActive = true });

        var student = TestEntities.Student(year);
        student.AdmissionDate = admissionDate;
        student.IsHostelResident = isHostelResident;
        db.Students.Add(student);
        await db.SaveChangesAsync();

        db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = student.Id, AcademicYearId = year.Id, ClassGradeId = classGrade.Id });
        db.ReceiptSequenceCounters.Add(new ReceiptSequenceCounter { AcademicYearId = year.Id, LastReceiptNumber = 0 });
        await db.SaveChangesAsync();

        return new Fixture(year.Id, classGrade.Id, student.Id, tuition.Id);
    }

    [Fact]
    public async Task Materializes_one_monthly_charge_per_month_from_admission_through_today()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, _, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 7, 10));

        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);

        Assert.Equal(4, charges.Count); // Apr, May, Jun, Jul
        Assert.All(charges, c => Assert.Equal(1000m, c.AmountDue));
        Assert.Contains(charges, c => c.ChargeMonth == new DateOnly(2025, 4, 1) && c.DueDate == new DateOnly(2025, 4, 10));
        Assert.Contains(charges, c => c.ChargeMonth == new DateOnly(2025, 7, 1));
    }

    [Fact]
    public async Task Repeated_calls_do_not_duplicate_charges()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, _, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 6, 1));

        await service.GetOutstandingChargesAsync(fixture.StudentId);
        var second = await service.GetOutstandingChargesAsync(fixture.StudentId);

        Assert.Equal(3, second.Count); // Apr, May, Jun
    }

    [Fact]
    public async Task Skips_hostel_specific_category_for_day_scholars()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10), isHostelResident: false);

        await using (var db = testDb.CreateContext())
        {
            var hostelCategory = TestEntities.FeeCategory("Hostel Fee", FeeRecurrence.Monthly, isHostelSpecific: true);
            db.FeeCategories.Add(hostelCategory);
            await db.SaveChangesAsync();
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = hostelCategory.Id, AcademicYearId = fixture.YearId, Amount = 5500m, DueDayOfMonth = 10, IsActive = true });
            await db.SaveChangesAsync();
        }

        var (service, _, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));
        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);

        Assert.All(charges, c => Assert.Equal("Tuition Fee", c.FeeCategory!.Name));
    }

    [Fact]
    public async Task Student_fee_assignment_overrides_the_class_wide_rate()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10), tuitionRate: 1000m);

        await using (var db = testDb.CreateContext())
        {
            db.StudentFeeAssignments.Add(new StudentFeeAssignment { StudentId = fixture.StudentId, AcademicYearId = fixture.YearId, FeeCategoryId = fixture.TuitionCategoryId, MonthlyAmount = 750m });
            await db.SaveChangesAsync();
        }

        var (service, _, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));
        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);

        Assert.All(charges, c => Assert.Equal(750m, c.AmountDue));
    }

    [Fact]
    public async Task One_time_category_is_materialized_only_once()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));

        await using (var db = testDb.CreateContext())
        {
            var misc = TestEntities.FeeCategory("Annual Day Fund", FeeRecurrence.OneTime, isHostelSpecific: false);
            db.FeeCategories.Add(misc);
            await db.SaveChangesAsync();
            db.FeeStructures.Add(new FeeStructure { FeeCategoryId = misc.Id, AcademicYearId = fixture.YearId, Amount = 500m, DueDayOfMonth = 1, IsActive = true });
            await db.SaveChangesAsync();
        }

        var (service, _, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 7, 20));
        var first = await service.GetOutstandingChargesAsync(fixture.StudentId);
        var second = await service.GetOutstandingChargesAsync(fixture.StudentId);

        Assert.Equal(1, first.Count(c => c.FeeCategory!.Name == "Annual Day Fund"));
        Assert.Equal(1, second.Count(c => c.FeeCategory!.Name == "Annual Day Fund"));
    }

    [Fact]
    public async Task Partial_payment_is_tracked_correctly_and_full_payment_removes_charge_from_outstanding()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, clock, currentUser) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));

        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);
        var aprilCharge = Assert.Single(charges);

        var receipt = await service.RecordPaymentAsync(new FeePaymentRequest(
            fixture.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today,
            [new FeePaymentLineRequest(aprilCharge.Id, 400m)]));

        Assert.Equal(400m, receipt.TotalAmount);
        Assert.Equal(currentUser.Id, receipt.CollectedByUserId);

        var afterPartial = await service.GetOutstandingChargesAsync(fixture.StudentId);
        var stillOutstanding = Assert.Single(afterPartial);
        Assert.Equal(400m, stillOutstanding.AmountPaid);
        Assert.Equal(600m, stillOutstanding.AmountDue - stillOutstanding.AmountPaid);

        await service.RecordPaymentAsync(new FeePaymentRequest(
            fixture.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today,
            [new FeePaymentLineRequest(aprilCharge.Id, 600m)]));

        var afterFull = await service.GetOutstandingChargesAsync(fixture.StudentId);
        Assert.Empty(afterFull);
    }

    [Fact]
    public async Task Payment_amount_is_capped_at_the_remaining_balance_never_overpaid()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, clock, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));

        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);
        var aprilCharge = Assert.Single(charges);

        var receipt = await service.RecordPaymentAsync(new FeePaymentRequest(
            fixture.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today,
            [new FeePaymentLineRequest(aprilCharge.Id, 5000m)])); // way more than the 1000 due

        Assert.Equal(1000m, receipt.TotalAmount);
    }

    [Fact]
    public async Task Receipt_numbers_are_sequential_per_year_and_isolated_across_years()
    {
        using var testDb = new SqliteTestDatabase();
        var fixtureA = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));

        await using (var db = testDb.CreateContext())
        {
            var yearB = new AcademicYear { Name = "2026-27", StartDate = new DateOnly(2026, 4, 1), EndDate = new DateOnly(2027, 3, 31), IsCurrent = false };
            db.AcademicYears.Add(yearB);
            await db.SaveChangesAsync();
            db.ReceiptSequenceCounters.Add(new ReceiptSequenceCounter { AcademicYearId = yearB.Id, LastReceiptNumber = 0 });
            await db.SaveChangesAsync();
        }

        var (service, clock, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));

        var charges = await service.GetOutstandingChargesAsync(fixtureA.StudentId);
        var charge = Assert.Single(charges);

        var receipt1 = await service.RecordPaymentAsync(new FeePaymentRequest(
            fixtureA.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today, [new FeePaymentLineRequest(charge.Id, 100m)]));
        var receipt2 = await service.RecordPaymentAsync(new FeePaymentRequest(
            fixtureA.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today, [new FeePaymentLineRequest(charge.Id, 100m)]));

        Assert.Equal("2025-26/00001", receipt1.ReceiptNumber);
        Assert.Equal("2025-26/00002", receipt2.ReceiptNumber);
    }

    [Fact]
    public async Task Waived_charges_are_excluded_from_outstanding()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, _, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));

        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);
        var charge = Assert.Single(charges);

        await using (var db = testDb.CreateContext())
        {
            var toWaive = await db.StudentFeeCharges.FindAsync(charge.Id);
            toWaive!.IsWaived = true;
            toWaive.WaivedReason = "Scholarship";
            await db.SaveChangesAsync();
        }

        var afterWaive = await service.GetOutstandingChargesAsync(fixture.StudentId);
        Assert.Empty(afterWaive);
    }

    [Fact]
    public async Task Multiple_lines_in_one_payment_produce_one_receipt_with_that_many_payment_lines()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, clock, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 6, 20)); // Apr, May, Jun charges

        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);
        Assert.Equal(3, charges.Count);

        var receipt = await service.RecordPaymentAsync(new FeePaymentRequest(
            fixture.StudentId, PaymentMode.Upi, "UPI123", null, null, "Paying 3 months at once", clock.Today,
            charges.Select(c => new FeePaymentLineRequest(c.Id, c.AmountDue)).ToList()));

        var reloaded = await service.GetReceiptAsync(receipt.Id);
        Assert.NotNull(reloaded);
        Assert.Equal(3, reloaded!.PaymentLines.Count);
        Assert.Equal(3000m, reloaded.TotalAmount);
    }

    [Fact]
    public async Task Dashboard_summary_reflects_todays_and_this_months_collections_and_outstanding()
    {
        // Regression test: SQLite can't translate SUM()/AVG() over decimal columns server-side, so this
        // exercises the real aggregate path (not just individual charge math) against the real provider.
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, clock, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 6, 20)); // Apr, May, Jun charges

        var charges = await service.GetOutstandingChargesAsync(fixture.StudentId);
        var april = charges.Single(c => c.ChargeMonth == new DateOnly(2025, 4, 1));
        var may = charges.Single(c => c.ChargeMonth == new DateOnly(2025, 5, 1));

        await service.RecordPaymentAsync(new FeePaymentRequest(
            fixture.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today, [new FeePaymentLineRequest(april.Id, 1000m)]));
        await service.RecordPaymentAsync(new FeePaymentRequest(
            fixture.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today, [new FeePaymentLineRequest(may.Id, 400m)]));

        var summary = await service.GetDashboardSummaryAsync();

        Assert.Equal(1400m, summary.CollectedToday);
        Assert.Equal(1400m, summary.CollectedThisMonth);
        Assert.Equal(1600m, summary.TotalOutstanding); // 600 remaining on May + 1000 unpaid June
        Assert.Equal(1, summary.DefaulterCount);
    }

    [Fact]
    public async Task Dashboard_summary_rejects_a_user_without_view_fees_permission()
    {
        using var testDb = new SqliteTestDatabase();
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();

        await using (var db = testDb.CreateContext())
        {
            var clerk = TestEntities.User(role: UserRole.Clerk);
            db.Users.Add(clerk);
            await db.SaveChangesAsync();
            currentUser.SetCurrentUser(clerk);
        }

        var clock = new FakeClock(new DateOnly(2025, 4, 20));
        var permissions = new PermissionService(currentUser);
        var auditLog = new AuditLogService(factory, currentUser, clock);
        var service = new FeeCollectionService(factory, permissions, auditLog, currentUser, clock);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetDashboardSummaryAsync());
    }

    [Fact]
    public async Task Search_receipts_filters_by_student_name_category_class_and_date_range()
    {
        using var testDb = new SqliteTestDatabase();
        var fixtureA = await SeedBasicFixtureAsync(testDb, new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31), new DateOnly(2025, 4, 10));
        var (service, clock, _) = await BuildServiceAsync(testDb, new DateOnly(2025, 4, 20));

        // A second student in a different class, paying a different (custom) charge.
        int studentBId, classBId;
        await using (var db = testDb.CreateContext())
        {
            var classB = TestEntities.ClassGrade(await db.AcademicYears.FirstAsync(y => y.Id == fixtureA.YearId), "Class VII", sortOrder: 1);
            var studentB = TestEntities.Student(await db.AcademicYears.FirstAsync(y => y.Id == fixtureA.YearId), "STU-2025-002");
            studentB.FirstName = "Priya";
            studentB.LastName = "Nair";
            db.AddRange(classB, studentB);
            await db.SaveChangesAsync();
            db.StudentAcademicRecords.Add(new StudentAcademicRecord { StudentId = studentB.Id, AcademicYearId = fixtureA.YearId, ClassGradeId = classB.Id });
            await db.SaveChangesAsync();
            studentBId = studentB.Id; classBId = classB.Id;
        }

        var tuitionCharges = await service.GetOutstandingChargesAsync(fixtureA.StudentId);
        await service.RecordPaymentAsync(new FeePaymentRequest(
            fixtureA.StudentId, PaymentMode.Cash, null, null, null, null, clock.Today, [new FeePaymentLineRequest(tuitionCharges.Single().Id, 1000m)]));

        var customCharge = await service.AddCustomChargeAsync(studentBId, "Late fee", 100m, clock.Today);
        await service.RecordPaymentAsync(new FeePaymentRequest(
            studentBId, PaymentMode.Cash, null, null, null, null, clock.Today, [new FeePaymentLineRequest(customCharge.Id, 100m)]));

        // Search by name.
        var byName = await service.SearchReceiptsAsync(new ReceiptFilter("Priya", null, null, null, null));
        Assert.Single(byName);
        Assert.Equal("Priya Nair", byName[0].Student.FullName);

        // Filter by fee category (only matches the Tuition Fee receipt).
        var byCategory = await service.SearchReceiptsAsync(new ReceiptFilter(null, fixtureA.TuitionCategoryId, null, null, null));
        Assert.Single(byCategory);
        Assert.Equal(fixtureA.StudentId, byCategory[0].StudentId);

        // Filter by class (only matches the second student's class).
        var byClass = await service.SearchReceiptsAsync(new ReceiptFilter(null, null, classBId, null, null));
        Assert.Single(byClass);
        Assert.Equal(studentBId, byClass[0].StudentId);

        // Date range excluding today returns nothing.
        var outsideRange = await service.SearchReceiptsAsync(new ReceiptFilter(null, null, null, clock.Today.AddDays(1), clock.Today.AddDays(5)));
        Assert.Empty(outsideRange);

        // No filters returns both.
        var all = await service.SearchReceiptsAsync(new ReceiptFilter(null, null, null, null, null));
        Assert.Equal(2, all.Count);
    }
}
