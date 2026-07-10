using AvSchool.Domain.Entities;
using AvSchool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AvSchool.Tests.Hostel;

/// <summary>These invariants are enforced by filtered unique indexes at the database level (see
/// HostelAllotmentConfiguration), as a backstop beneath the service-layer checks. These tests bypass
/// any service layer entirely and write straight to the DbContext, to prove the DB itself blocks the
/// violation even if a future service-layer bug doesn't.</summary>
public class HostelAllotmentInvariantsTests
{
    [Fact]
    public async Task Rejects_second_active_allotment_for_same_student()
    {
        using var testDb = new SqliteTestDatabase();
        await using var db = testDb.CreateContext();

        var year = TestEntities.AcademicYear();
        var user = TestEntities.User();
        var block = TestEntities.HostelBlock();
        var student = TestEntities.Student(year);
        var roomA = TestEntities.Room(block, "101");
        var roomB = TestEntities.Room(block, "102");

        db.AddRange(year, user, block, student, roomA, roomB);
        await db.SaveChangesAsync();

        db.HostelAllotments.Add(new HostelAllotment
        {
            Student = student,
            Room = roomA,
            BedNumber = 1,
            AllotmentDate = new DateOnly(2025, 4, 15),
            CreatedByUser = user
        });
        await db.SaveChangesAsync();

        db.HostelAllotments.Add(new HostelAllotment
        {
            Student = student,
            Room = roomB,
            BedNumber = 1,
            AllotmentDate = new DateOnly(2025, 5, 1),
            CreatedByUser = user
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Rejects_second_active_occupant_of_same_bed()
    {
        using var testDb = new SqliteTestDatabase();
        await using var db = testDb.CreateContext();

        var year = TestEntities.AcademicYear();
        var user = TestEntities.User();
        var block = TestEntities.HostelBlock();
        var studentA = TestEntities.Student(year, "STU-2025-001");
        var studentB = TestEntities.Student(year, "STU-2025-002");
        var room = TestEntities.Room(block, "101", bedCapacity: 2);

        db.AddRange(year, user, block, studentA, studentB, room);
        await db.SaveChangesAsync();

        db.HostelAllotments.Add(new HostelAllotment
        {
            Student = studentA,
            Room = room,
            BedNumber = 1,
            AllotmentDate = new DateOnly(2025, 4, 15),
            CreatedByUser = user
        });
        await db.SaveChangesAsync();

        db.HostelAllotments.Add(new HostelAllotment
        {
            Student = studentB,
            Room = room,
            BedNumber = 1,
            AllotmentDate = new DateOnly(2025, 5, 1),
            CreatedByUser = user
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Allows_a_new_active_allotment_once_the_prior_one_is_vacated()
    {
        using var testDb = new SqliteTestDatabase();
        await using var db = testDb.CreateContext();

        var year = TestEntities.AcademicYear();
        var user = TestEntities.User();
        var block = TestEntities.HostelBlock();
        var student = TestEntities.Student(year);
        var roomA = TestEntities.Room(block, "101");
        var roomB = TestEntities.Room(block, "102");

        db.AddRange(year, user, block, student, roomA, roomB);
        await db.SaveChangesAsync();

        var firstAllotment = new HostelAllotment
        {
            Student = student,
            Room = roomA,
            BedNumber = 1,
            AllotmentDate = new DateOnly(2025, 4, 15),
            CreatedByUser = user
        };
        db.HostelAllotments.Add(firstAllotment);
        await db.SaveChangesAsync();

        firstAllotment.VacateDate = new DateOnly(2025, 6, 1);
        db.HostelAllotments.Add(new HostelAllotment
        {
            Student = student,
            Room = roomB,
            BedNumber = 1,
            AllotmentDate = new DateOnly(2025, 6, 1),
            CreatedByUser = user
        });

        // Should succeed: only one of the two rows has VacateDate == null at save time.
        await db.SaveChangesAsync();

        var activeCount = await db.HostelAllotments.CountAsync(a => a.StudentId == student.Id && a.VacateDate == null);
        Assert.Equal(1, activeCount);
    }
}
