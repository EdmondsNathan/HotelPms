using HotelPms.Domain.Entities;
using HotelPms.Persistence.Configurations.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class GuestConfiguration : IEntityTypeConfiguration<Guest>
{
    public void Configure(EntityTypeBuilder<Guest> builder)
    {
        builder.ToTable("Guests");

        // Identity
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        // Value Objects
        builder.ComplexProperty(g => g.Name, name => name.ConfigureName());
        builder.ConfigureContactInfo(g => g.ContactInfo);

        // Relationships
        builder.Navigation(g => g.Membership).AutoInclude();
    }
}
