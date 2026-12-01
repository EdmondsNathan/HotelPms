using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations");

        // Primary Key
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        // Relationships
        builder.HasOne(r => r.Guest)
            .WithMany()
            .HasForeignKey(r => r.GuestId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Property)
            .WithMany()
            .HasForeignKey(r => r.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Room)
            .WithMany()
            .HasForeignKey(r => r.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.RoomType)
            .WithMany()
            .HasForeignKey(r => r.RoomTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Value Objects
        builder.Property(r => r.DateIn).IsRequired();
        builder.Property(r => r.DateOut).IsRequired();

        builder.OwnsMany(r => r.Rates, rate =>
        {
            // Value Objects
            rate.Property(rt => rt.Date).IsRequired();

            rate.OwnsOne(rt => rt.Money, money =>
            {
                // Value Objects
                money.Property(m => m.Amount).IsRequired().HasPrecision(18, 2);
                money.Property(m => m.Currency).IsRequired().HasMaxLength(3);
            });
        });
        
        // Enums
        builder.Property(r => r.ReservationStatus);
        
    }
}
