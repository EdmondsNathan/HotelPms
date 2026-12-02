using System.Linq.Expressions;
using HotelPms.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Extensions;

public static class ContactInfoConfigurationExtensions
{
    public static EntityTypeBuilder<TEntity> ConfigureContactInfo<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, ContactInfo?>> navigationExpression)
        where TEntity : class
    {
        builder.ComplexProperty(navigationExpression, contact =>
        {
            contact.ComplexProperty(c => c.Address, address => address.ConfigureAddress());
        });

        var tableName = builder.Metadata.GetTableName() ?? typeof(TEntity).Name;
        var prefix = (navigationExpression.Body as MemberExpression 
                ?? throw new ArgumentException("Expression must reference a property.",
                nameof(navigationExpression)))
            .Member.Name;

        builder.ToTable(t => t.HasCheckConstraint(
            name: $"CK_{tableName}_{prefix}_AtLeastOneRequired",
            sql: $"""
                  ("{prefix}_Address_Line1" IS NOT NULL 
                   OR "{prefix}_PhoneNumber" IS NOT NULL 
                   OR "{prefix}_EmailAddress" IS NOT NULL)
                  """
        ));

        return builder;
    }
}
