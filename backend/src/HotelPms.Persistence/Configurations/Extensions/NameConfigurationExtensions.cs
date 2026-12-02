using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Extensions;

public static class NameConfigurationExtensions
{
    public static ComplexPropertyBuilder<Name> ConfigureName(this ComplexPropertyBuilder<Name> builder)
    {
        builder.Property(n => n.FirstName).HasMaxLength(Name.MaxLength);
        builder.Property(n => n.LastName).HasMaxLength(Name.MaxLength);

        return builder;
    }
}
