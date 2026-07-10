using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class ReceiptSequenceCounterConfiguration : IEntityTypeConfiguration<ReceiptSequenceCounter>
{
    public void Configure(EntityTypeBuilder<ReceiptSequenceCounter> builder)
    {
        builder.HasKey(c => c.AcademicYearId);
        builder.HasOne(c => c.AcademicYear)
            .WithMany()
            .HasForeignKey(c => c.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
