using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Extensions;

public static class MoneyConfigurationExtensions
{
    public static OwnedNavigationBuilder<TEntity, Money> ConfigureMoney<TEntity>(this OwnedNavigationBuilder<TEntity, Money> builder)
        where TEntity : class
    {
        builder.Property(m => m.Amount).HasPrecision(18, 2);
        builder.Property(m => m.Currency).HasMaxLength(3);

        return builder;
    }

    public static ComplexPropertyBuilder<Money> ConfigureMoney(this ComplexPropertyBuilder<Money> builder)
    {
        builder.Property(m => m.Amount).HasPrecision(18, 2);
        builder.Property(m => m.Currency).HasMaxLength(3);

        return builder;
    }
}
