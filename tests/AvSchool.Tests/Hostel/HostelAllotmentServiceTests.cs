using AvSchool.Data.Services;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Hostel;

public class HostelAllotmentServiceTests
{
    private static async Task<(HostelAllotmentService service, User currentUser)> BuildServiceAsync(SqliteTestDatabase testDb)
    {
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();

        User warden;
        await using (var db = testDb.CreateContext())
        {
            warden = TestEntities.User(username: $"warden_{Guid.NewGuid():N}", role: UserRole.Warden);
            db.Users.Add(warden);
            await db.SaveChangesAsync();
        }
        currentUser.SetCurrentUser(warden);

        var permissions = new PermissionService(currentUser);
        var auditLog = new AuditLogService(factory, currentUser, new SystemClock());
        var service = new HostelAllotmentService(factory, permissions, auditLog, currentUser);
        return (service, warden);
    }

    private record Fixture(int Room101Id, int Room102Id, int StudentAId, int StudentBId);

    private static async Task<Fixture> SeedAsync(SqliteTestDatabase testDb, int room101Capacity = 2, bool room102Active = true)
    {
        await using var db = testDb.CreateContext();
        var block = TestEntities.HostelBlock();
        var year = TestEntities.AcademicYear();
        var room101 = TestEntities.Room(block, "101", bedCapacity: room101Capacity);
        var room102 = TestEntities.Room(block, "102", bedCapacity: 2);
        room102.IsActive = room102Active;
        var studentA = TestEntities.Student(year, "STU-2025-001");
        var studentB = TestEntities.Student(year, "STU-2025-002");
        db.AddRange(block, year, room101, room102, studentA, studentB);
        await db.SaveChangesAsync();
        return new Fixture(room101.Id, room102.Id, studentA.Id, studentB.Id);
    }

    [Fact]
    public async Task Allots_a_student_to_an_open_bed()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb);
        var (service, _) = await BuildServiceAsync(testDb);

        var result = await service.AllotAsync(fixture.StudentAId, fixture.Room101Id, bedNumber: 1, confirmTransfer: false, new DateOnly(2025, 4, 15));

        Assert.False(result.RequiresTransferConfirmation);
        Assert.NotNull(result.NewAllotment);
        Assert.Equal(fixture.Room101Id, result.NewAllotment!.RoomId);

        await using var db = testDb.CreateContext();
        Assert.True((await db.Students.FindAsync(fixture.StudentAId))!.IsHostelResident);
    }

    [Fact]
    public async Task Rejects_allotting_a_full_room()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb, room101Capacity: 1);
        var (service, _) = await BuildServiceAsync(testDb);

        await service.AllotAsync(fixture.StudentAId, fixture.Room101Id, 1, false, new DateOnly(2025, 4, 15));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AllotAsync(fixture.StudentBId, fixture.Room101Id, 2, false, new DateOnly(2025, 4, 16)));
    }

    [Fact]
    public async Task Rejects_allotting_an_already_occupied_bed_number()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb);
        var (service, _) = await BuildServiceAsync(testDb);

        await service.AllotAsync(fixture.StudentAId, fixture.Room101Id, 1, false, new DateOnly(2025, 4, 15));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AllotAsync(fixture.StudentBId, fixture.Room101Id, 1, false, new DateOnly(2025, 4, 16)));
    }

    [Fact]
    public async Task Rejects_allotting_to_an_inactive_room()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb, room102Active: false);
        var (service, _) = await BuildServiceAsync(testDb);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AllotAsync(fixture.StudentAId, fixture.Room102Id, 1, false, new DateOnly(2025, 4, 15)));
    }

    [Fact]
    public async Task Existing_active_allotment_requires_confirmation_before_transferring()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb);
        var (service, _) = await BuildServiceAsync(testDb);

        await service.AllotAsync(fixture.StudentAId, fixture.Room101Id, 1, false, new DateOnly(2025, 4, 15));

        // Attempting to allot elsewhere without confirming should not change anything.
        var result = await service.AllotAsync(fixture.StudentAId, fixture.Room102Id, 1, confirmTransfer: false, new DateOnly(2025, 5, 1));
        Assert.True(result.RequiresTransferConfirmation);
        Assert.NotNull(result.ExistingAllotment);

        var stillActive = await service.GetActiveAllotmentAsync(fixture.StudentAId);
        Assert.Equal(fixture.Room101Id, stillActive!.RoomId);

        // Confirming completes the transfer: old row vacated, new one active.
        var transferResult = await service.AllotAsync(fixture.StudentAId, fixture.Room102Id, 1, confirmTransfer: true, new DateOnly(2025, 5, 1));
        Assert.False(transferResult.RequiresTransferConfirmation);

        var nowActive = await service.GetActiveAllotmentAsync(fixture.StudentAId);
        Assert.Equal(fixture.Room102Id, nowActive!.RoomId);
    }

    [Fact]
    public async Task Vacate_ends_the_active_allotment_with_no_replacement()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb);
        var (service, _) = await BuildServiceAsync(testDb);

        await service.AllotAsync(fixture.StudentAId, fixture.Room101Id, 1, false, new DateOnly(2025, 4, 15));
        await service.VacateAsync(fixture.StudentAId, new DateOnly(2025, 6, 1));

        var active = await service.GetActiveAllotmentAsync(fixture.StudentAId);
        Assert.Null(active);

        await using var db = testDb.CreateContext();
        Assert.False((await db.Students.FindAsync(fixture.StudentAId))!.IsHostelResident);
    }

    [Fact]
    public async Task Vacate_throws_when_student_has_no_active_allotment()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb);
        var (service, _) = await BuildServiceAsync(testDb);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.VacateAsync(fixture.StudentAId, new DateOnly(2025, 6, 1)));
    }

    [Fact]
    public async Task Dashboard_summary_computes_rooms_beds_and_hostel_fees_pending()
    {
        using var testDb = new SqliteTestDatabase();
        var fixture = await SeedAsync(testDb); // room101 cap 2 (active), room102 cap 2 (active)
        var (service, _) = await BuildServiceAsync(testDb);

        await service.AllotAsync(fixture.StudentAId, fixture.Room101Id, 1, false, new DateOnly(2025, 4, 15));

        int hostelCategoryId, yearId;
        await using (var db = testDb.CreateContext())
        {
            var year = await db.AcademicYears.FirstAsync();
            var hostelFee = TestEntities.FeeCategory("Hostel Fee", isHostelSpecific: true);
            db.FeeCategories.Add(hostelFee);
            await db.SaveChangesAsync();
            hostelCategoryId = hostelFee.Id; yearId = year.Id;

            db.StudentFeeCharges.Add(new StudentFeeCharge
            {
                StudentId = fixture.StudentAId, AcademicYearId = yearId, FeeCategoryId = hostelCategoryId,
                DueDate = new DateOnly(2025, 5, 10), AmountDue = 5500m, AmountPaid = 2000m
            });
            await db.SaveChangesAsync();
        }

        var summary = await service.GetDashboardSummaryAsync();

        Assert.Equal(2, summary.TotalRooms);
        Assert.Equal(1, summary.OccupiedBeds);
        Assert.Equal(3, summary.VacantBeds); // 4 total beds - 1 occupied
        Assert.Equal(3500m, summary.HostelFeesPending);
    }

    [Fact]
    public async Task Dashboard_summary_rejects_a_user_without_view_hostel_permission()
    {
        using var testDb = new SqliteTestDatabase();
        await SeedAsync(testDb);
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();

        await using (var db = testDb.CreateContext())
        {
            var clerk = TestEntities.User(role: UserRole.Clerk);
            db.Users.Add(clerk);
            await db.SaveChangesAsync();
            currentUser.SetCurrentUser(clerk);
        }

        var permissions = new PermissionService(currentUser);
        var auditLog = new AuditLogService(factory, currentUser, new SystemClock());
        var service = new HostelAllotmentService(factory, permissions, auditLog, currentUser);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetDashboardSummaryAsync());
    }
}
