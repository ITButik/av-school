using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class HostelAllotmentConfiguration : IEntityTypeConfiguration<HostelAllotment>
{
    public void Configure(EntityTypeBuilder<HostelAllotment> builder)
    {
        // At most one active (VacateDate == null) allotment per student.
        builder.HasIndex(a => a.StudentId)
            .IsUnique()
            .HasFilter("VacateDate IS NULL")
            .HasDatabaseName("ux_allotment_active_student");

        // At most one active occupant per bed in a room.
        builder.HasIndex(a => new { a.RoomId, a.BedNumber })
            .IsUnique()
            .HasFilter("VacateDate IS NULL AND BedNumber IS NOT NULL")
            .HasDatabaseName("ux_allotment_active_bed");

        builder.HasOne(a => a.Student)
            .WithMany(s => s.HostelAllotments)
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Room)
            .WithMany(r => r.Allotments)
            .HasForeignKey(a => a.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.CreatedByUser)
            .WithMany()
            .HasForeignKey(a => a.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
