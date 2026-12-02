using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Extensions;

public static class AddressConfigurationExtensions
{
    public static ComplexPropertyBuilder<Address> ConfigureAddress(this ComplexPropertyBuilder<Address> builder)
    {
        builder.Property(a => a.Line1).HasMaxLength(Address.MaxLength);
        builder.Property(a => a.Line2).HasMaxLength(Address.MaxLength);
        builder.Property(a => a.City).HasMaxLength(Address.MaxLength);
        builder.Property(a => a.Region).HasMaxLength(Address.MaxLength);
        builder.Property(p => p.PostalCode).HasMaxLength(Address.MaxPostalCodeLength);
        builder.Property(p => p.Country).HasMaxLength(Address.MaxLength);

        return builder;
    }
}
