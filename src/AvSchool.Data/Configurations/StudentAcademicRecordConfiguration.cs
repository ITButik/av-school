using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class StudentAcademicRecordConfiguration : IEntityTypeConfiguration<StudentAcademicRecord>
{
    public void Configure(EntityTypeBuilder<StudentAcademicRecord> builder)
    {
        // A student can have at most one academic placement per year — this is what makes class
        // promotion (FR-13) a safe bulk-insert: promoting into a year that already has a record for
        // that student is rejected here rather than silently creating a duplicate row.
        builder.HasIndex(r => new { r.StudentId, r.AcademicYearId })
            .IsUnique()
            .HasDatabaseName("ux_academic_record_student_year");

        // Backstop beneath ClassSectionService's "no students on record" check: a class/section with any
        // academic record referencing it (this year or a past one) cannot be deleted out from under history.
        builder.HasOne(r => r.ClassGrade)
            .WithMany()
            .HasForeignKey(r => r.ClassGradeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Section)
            .WithMany()
            .HasForeignKey(r => r.SectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
