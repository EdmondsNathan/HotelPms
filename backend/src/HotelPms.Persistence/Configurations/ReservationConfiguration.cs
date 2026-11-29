using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.DateIn).IsRequired();

        builder.Property(r => r.DateOut).IsRequired();

        builder.HasOne(r => r.Guest)
            .WithMany()
            .HasForeignKey(r => r.GuestId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.Property(r => r.ReservationStatus).IsRequired();
        
        builder.OwnsMany(r => r.Rates, rate =>
        {
            rate.Property(rt => rt.Date).IsRequired();

            rate.OwnsOne(rt => rt.Money, money =>
            {
                money.Property(m => m.Amount).IsRequired().HasPrecision(18, 2);

                money.Property(m => m.Currency).IsRequired().HasMaxLength(3);
            });
        });
    }
}
