using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations;

public class GuestConfiguration : IEntityTypeConfiguration<Guest>
{
    public void Configure(EntityTypeBuilder<Guest> builder)
    {
        builder.ToTable("Guests");

        // Primary Key
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        // Navigation Properties
        builder.HasOne(g => g.Membership)
            .WithOne(m => m.Guest)
            .HasForeignKey<Membership>(m => m.GuestId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Value Objects
        builder.Property(g => g.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(g => g.LastName).IsRequired().HasMaxLength(100);

        builder.OwnsOne(g => g.ContactInfo, contact =>
        {
            // Value Objects
            contact.Property(c => c.PhoneNumber).HasMaxLength(20);
            contact.Property(c => c.EmailAddress).HasMaxLength(100);

            contact.OwnsOne(c => c.Address, address =>
            {
                // Value Objects
                address.Property(a => a.Line1).IsRequired().HasMaxLength(100);
                address.Property(a => a.Line2).HasMaxLength(100);
                address.Property(a => a.City).IsRequired().HasMaxLength(100);
                address.Property(a => a.Region).HasMaxLength(100);
                address.Property(p => p.PostalCode).HasMaxLength(20);
                address.Property(p => p.Country).IsRequired().HasMaxLength(100);
            });
        });
    }
}
