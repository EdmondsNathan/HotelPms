using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.ToTable("RoomTypes");

        // Primary Keys
        builder.HasKey(rt => rt.Id);
        builder.Property(rt => rt.Id).ValueGeneratedNever();

        // Relationships
        builder.HasOne(rt => rt.Property)
            .WithMany()
            .HasForeignKey(rt => rt.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Value Objects
        builder.Property(rt => rt.Name).IsRequired().HasMaxLength(100);
        builder.Property(rt => rt.Description).IsRequired().HasMaxLength(500);
        builder.Property(rt => rt.MaxOccupancy).IsRequired();
    }
}
