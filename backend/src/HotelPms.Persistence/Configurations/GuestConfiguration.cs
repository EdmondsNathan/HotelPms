using HotelPms.Domain.Entities;
using HotelPms.Persistence.Configurations.Extensions;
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

        // Relationships
        builder.Navigation(g => g.Membership).AutoInclude();

        // Value Objects
        builder.ComplexProperty(g => g.Name, name => name.ConfigureName());
        builder.ConfigureContactInfo(g => g.ContactInfo);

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
