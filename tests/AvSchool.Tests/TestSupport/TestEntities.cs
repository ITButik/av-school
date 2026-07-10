using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Tests.TestSupport;

/// <summary>Minimal valid entity builders, so invariant tests can focus on the behavior under test
/// instead of re-stating every required foreign key each time.</summary>
public static class TestEntities
{
    public static AcademicYear AcademicYear(string name = "2025-26") => new()
    {
        Name = name,
        StartDate = new DateOnly(2025, 4, 1),
        EndDate = new DateOnly(2026, 3, 31),
        IsCurrent = true
    };

    public static User User(string username = "admin", UserRole role = UserRole.Admin) => new()
    {
        FullName = "Test User",
        Username = username,
        PasswordHash = "irrelevant-for-tests",
        Role = role,
        CreatedAtUtc = DateTime.UtcNow
    };

    public static Student Student(AcademicYear year, string admissionNumber = "STU-2025-001") => new()
    {
        AdmissionNumber = admissionNumber,
        AdmissionDate = new DateOnly(2025, 4, 10),
        AdmissionAcademicYear = year,
        FirstName = "Test",
        LastName = "Student"
    };

    public static ClassGrade ClassGrade(AcademicYear year, string name = "Class VI", int sortOrder = 0) => new()
    {
        AcademicYear = year,
        Name = name,
        SortOrder = sortOrder
    };

    public static FeeCategory FeeCategory(string name = "Tuition Fee", FeeRecurrence recurrence = FeeRecurrence.Monthly, bool isHostelSpecific = false) => new()
    {
        Name = name,
        Recurrence = recurrence,
        IsHostelSpecific = isHostelSpecific,
        IsActive = true
    };

    public static HostelBlock HostelBlock() => new() { Name = "Main Hostel Block", Type = HostelBlockType.Mixed };

    public static Room Room(HostelBlock block, string roomNumber = "101", int bedCapacity = 2) => new()
    {
        HostelBlock = block,
        RoomNumber = roomNumber,
        Floor = 1,
        Type = RoomType.Double,
        BedCapacity = bedCapacity,
        IsActive = true
    };
}
