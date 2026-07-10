using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class AdmissionNumberSequenceCounterConfiguration : IEntityTypeConfiguration<AdmissionNumberSequenceCounter>
{
    public void Configure(EntityTypeBuilder<AdmissionNumberSequenceCounter> builder)
    {
        builder.HasKey(c => c.AcademicYearId);
        builder.HasOne(c => c.AcademicYear)
            .WithMany()
            .HasForeignKey(c => c.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
