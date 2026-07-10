using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;

namespace AvSchool.Data.Seed;

/// <summary>Pre-populates sensible defaults on first-time setup (FR-4, FR-15, FR-29). All rows are
/// ordinary editable data afterward, not hardcoded behavior.</summary>
public static class DefaultDataSeeder
{
    private static readonly string[] DefaultClassNames =
    [
        "Nursery", "LKG", "UKG",
        "Class I", "Class II", "Class III", "Class IV", "Class V",
        "Class VI", "Class VII", "Class VIII", "Class IX", "Class X",
        "Class XI", "Class XII"
    ];

    public static void SeedDefaultClassesAndSections(AppDbContext db, int academicYearId)
    {
        for (var i = 0; i < DefaultClassNames.Length; i++)
        {
            var classGrade = new ClassGrade
            {
                AcademicYearId = academicYearId,
                Name = DefaultClassNames[i],
                SortOrder = i
            };
            classGrade.Sections.Add(new Section { Name = "A" });
            db.ClassGrades.Add(classGrade);
        }
    }

    public static void SeedDefaultFeeCategories(AppDbContext db)
    {
        db.FeeCategories.AddRange(
            new FeeCategory { Name = "Tuition Fee", Recurrence = FeeRecurrence.Monthly, IsHostelSpecific = false },
            new FeeCategory { Name = "Hostel Fee", Recurrence = FeeRecurrence.Monthly, IsHostelSpecific = true },
            new FeeCategory { Name = "Miscellaneous", Recurrence = FeeRecurrence.OneTime, IsHostelSpecific = false }
        );
    }

    public static void SeedDefaultHostelBlock(AppDbContext db)
    {
        db.HostelBlocks.Add(new HostelBlock { Name = "Main Hostel Block", Type = HostelBlockType.Mixed });
    }

    /// <summary>Single-row schema marker checked by SqliteBackupService to recognize a genuine
    /// AV School backup file during restore.</summary>
    public static void SeedAppMetadata(AppDbContext db)
    {
        db.AppMetadata.Add(new AppMetadata { SchemaMarker = "AvSchool", SchemaVersion = 1 });
    }
}
