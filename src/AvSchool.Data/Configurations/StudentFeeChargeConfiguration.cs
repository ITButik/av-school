using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class StudentFeeChargeConfiguration : IEntityTypeConfiguration<StudentFeeCharge>
{
    public void Configure(EntityTypeBuilder<StudentFeeCharge> builder)
    {
        // Prevent materializing the same student/category/month charge twice. Custom ("other") charges
        // have FeeCategoryId == null and are excluded from this uniqueness constraint.
        builder.HasIndex(c => new { c.StudentId, c.FeeCategoryId, c.ChargeMonth })
            .IsUnique()
            .HasFilter("FeeCategoryId IS NOT NULL")
            .HasDatabaseName("ux_charge_student_category_month");

        builder.HasOne(c => c.Student)
            .WithMany()
            .HasForeignKey(c => c.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
