using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Extensions;

public static class ComplexPropertyBuilderExtensions
{
    public static ComplexPropertyBuilder<Name> ConfigureName(this ComplexPropertyBuilder<Name> builder)
    {
        builder.Property(n => n.FirstName).IsRequired().HasMaxLength(Name.FirstNameMaxLength);
        builder.Property(n => n.LastName).IsRequired().HasMaxLength(Name.LastNameMaxLength);

        return builder;
    }
}
