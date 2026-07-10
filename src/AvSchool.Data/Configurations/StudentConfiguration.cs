using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.HasIndex(s => s.AdmissionNumber).IsUnique();

        builder.HasOne(s => s.AdmissionAcademicYear)
            .WithMany()
            .HasForeignKey(s => s.AdmissionAcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
