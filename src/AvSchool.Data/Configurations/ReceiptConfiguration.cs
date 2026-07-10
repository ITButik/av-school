using AvSchool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvSchool.Data.Configurations;

public class ReceiptConfiguration : IEntityTypeConfiguration<Receipt>
{
    public void Configure(EntityTypeBuilder<Receipt> builder)
    {
        builder.HasIndex(r => r.ReceiptNumber).IsUnique();

        builder.HasOne(r => r.CollectedByUser)
            .WithMany()
            .HasForeignKey(r => r.CollectedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
