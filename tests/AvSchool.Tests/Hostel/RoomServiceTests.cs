using AvSchool.Data.Services;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
using AvSchool.Domain.Services;
using AvSchool.Tests.Auth;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Hostel;

public class RoomServiceTests
{
    private static RoomService BuildService(SqliteTestDatabase testDb)
    {
        var factory = new SingleContextFactory(testDb);
        var currentUser = new CurrentUserService();
        currentUser.SetCurrentUser(TestEntities.User(role: UserRole.Warden));
        var permissions = new PermissionService(currentUser);
        return new RoomService(factory, permissions);
    }

    [Fact]
    public async Task Creates_a_room_attached_to_the_seeded_hostel_block()
    {
        using var testDb = new SqliteTestDatabase();
        await using (var db = testDb.CreateContext())
        {
            db.HostelBlocks.Add(TestEntities.HostelBlock());
            await db.SaveChangesAsync();
        }

        var service = BuildService(testDb);
        var room = await service.CreateRoomAsync("204", floor: 2, RoomType.Triple, bedCapacity: 3, notes: null);

        await using var verifyDb = testDb.CreateContext();
        var saved = await verifyDb.Rooms.FindAsync(room.Id);
        Assert.NotNull(saved);
        Assert.Equal("204", saved!.RoomNumber);
    }

    [Fact]
    public async Task GetRooms_reports_occupancy_from_active_allotments_only()
    {
        using var testDb = new SqliteTestDatabase();
        int roomId, studentAId, studentBId, userId;
        await using (var db = testDb.CreateContext())
        {
            var block = TestEntities.HostelBlock();
            var year = TestEntities.AcademicYear();
            var room = TestEntities.Room(block, "108", bedCapacity: 2);
            var studentA = TestEntities.Student(year, "STU-2025-001");
            var studentB = TestEntities.Student(year, "STU-2025-002");
            var user = TestEntities.User();
            db.AddRange(block, year, room, studentA, studentB, user);
            await db.SaveChangesAsync();
            roomId = room.Id; studentAId = studentA.Id; studentBId = studentB.Id; userId = user.Id;

            db.HostelAllotments.Add(new HostelAllotment { StudentId = studentAId, RoomId = roomId, BedNumber = 1, AllotmentDate = new DateOnly(2025, 4, 1), CreatedByUserId = userId });
            // Vacated — should not count.
            db.HostelAllotments.Add(new HostelAllotment { StudentId = studentBId, RoomId = roomId, BedNumber = 2, AllotmentDate = new DateOnly(2025, 4, 1), VacateDate = new DateOnly(2025, 5, 1), CreatedByUserId = userId });
            await db.SaveChangesAsync();
        }

        var service = BuildService(testDb);
        var rooms = await service.GetRoomsAsync();
        var reported = Assert.Single(rooms, r => r.Room.Id == roomId);

        Assert.Equal(1, reported.OccupiedBeds);
    }

    [Fact]
    public async Task Rejects_reducing_capacity_below_current_occupancy()
    {
        using var testDb = new SqliteTestDatabase();
        int roomId;
        await using (var db = testDb.CreateContext())
        {
            var block = TestEntities.HostelBlock();
            var year = TestEntities.AcademicYear();
            var room = TestEntities.Room(block, "301", bedCapacity: 2);
            var student = TestEntities.Student(year);
            var user = TestEntities.User();
            db.AddRange(block, year, room, student, user);
            await db.SaveChangesAsync();
            roomId = room.Id;

            db.HostelAllotments.Add(new HostelAllotment { StudentId = student.Id, RoomId = roomId, BedNumber = 1, AllotmentDate = new DateOnly(2025, 4, 1), CreatedByUserId = user.Id });
            await db.SaveChangesAsync();
        }

        var service = BuildService(testDb);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateRoomAsync(roomId, "301", 3, RoomType.Single, bedCapacity: 0, notes: null));
    }

    [Fact]
    public async Task Deactivate_and_reactivate_toggle_is_active()
    {
        using var testDb = new SqliteTestDatabase();
        await using (var db = testDb.CreateContext())
        {
            db.HostelBlocks.Add(TestEntities.HostelBlock());
            await db.SaveChangesAsync();
        }

        var service = BuildService(testDb);
        var room = await service.CreateRoomAsync("112", 1, RoomType.Single, 1, null);

        await service.DeactivateRoomAsync(room.Id);
        await using (var db = testDb.CreateContext())
            Assert.False((await db.Rooms.FindAsync(room.Id))!.IsActive);

        await service.ReactivateRoomAsync(room.Id);
        await using (var db = testDb.CreateContext())
            Assert.True((await db.Rooms.FindAsync(room.Id))!.IsActive);
    }
}
