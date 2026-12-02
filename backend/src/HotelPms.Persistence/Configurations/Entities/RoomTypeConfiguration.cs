using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.ToTable("RoomTypes", table =>
        {
            table.HasCheckConstraint(
                $"CK_RoomTypes_{nameof(RoomType.MaxOccupancy)}_Positive",
                $"\"{nameof(RoomType.MaxOccupancy)}\" > 0");
        });

        // Primary Keys
        builder.HasKey(rt => rt.Id);
        builder.Property(rt => rt.Id).ValueGeneratedNever();

        // Relationships
        builder.HasOne(rt => rt.Property)
            .WithMany()
            .HasForeignKey(rt => rt.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Value Objects
        builder.Property(rt => rt.Name).HasMaxLength(RoomType.MaxNameLength);
        builder.Property(rt => rt.Description).HasMaxLength(RoomType.MaxDescriptionLength);

        builder.Property(rt => rt.MaxOccupancy);
    }
}
