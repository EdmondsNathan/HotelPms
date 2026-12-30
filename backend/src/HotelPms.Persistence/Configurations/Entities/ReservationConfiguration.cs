using HotelPms.Domain.Entities;
using HotelPms.Persistence.Configurations.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql;

namespace HotelPms.Persistence.Configurations.Entities;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public static bool IsConfirmationCodeCollision(Exception? exception) => exception is PostgresException
    {
        SqlState: PostgresErrorCodes.UniqueViolation,
        ConstraintName: "IX_Reservations_ConfirmationCode"
    };

    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations");

        // Identity
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.ConfirmationCode)
            .HasMaxLength(9)
            .HasDefaultValueSql("""'R' || lpad(((('x' || left(replace(gen_random_uuid()::text, '-', ''), 12))::bit(48)::bigint) % 100000000)::text, 8, '0')""");
        builder.HasIndex(r => r.ConfirmationCode).IsUnique();

        // Scalar Properties
        builder.Property(r => r.DateIn);
        builder.Property(r => r.DateOut);
        builder.Property(r => r.ReservationStatus);

        // Value Objects
        builder.OwnsMany(r => r.Rates, rate =>
        {
            rate.ToTable("ReservationRates");
            rate.ConfigureRate();
        });

        builder.Navigation(r => r.Rates).HasField("_rates").UsePropertyAccessMode(PropertyAccessMode.Field);

        // Relationships
        builder.HasOne(r => r.Guest)
            .WithMany()
            .HasForeignKey(r => r.GuestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Room)
            .WithMany()
            .HasForeignKey(r => r.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.RoomType)
            .WithMany()
            .HasForeignKey(r => r.RoomTypeId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
