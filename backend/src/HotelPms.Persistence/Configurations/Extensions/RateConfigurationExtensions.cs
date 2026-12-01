using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Extensions;

public static class RateConfigurationExtensions
{
    public static OwnedNavigationBuilder<TEntity, Rate> ConfigureRate<TEntity>(this OwnedNavigationBuilder<TEntity, Rate> builder)
        where TEntity : class
    {
        builder.Property(r => r.Date);
        builder.OwnsOne(r => r.Money, money => money.ConfigureMoney());

        return builder;
    }

    public static ComplexPropertyBuilder<Rate> ConfigureRate(this ComplexPropertyBuilder<Rate> builder)
    {
        builder.Property(r => r.Date);
        builder.ComplexProperty(r => r.Money, money => money.ConfigureMoney());

        return builder;
    }
}
