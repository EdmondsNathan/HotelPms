using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.ToTable("Properties");

        // Identity
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        // Scalar Properties
        builder.Property(p => p.Name).IsRequired().HasMaxLength(Property.MaxNameLength);
        builder.Property(p => p.BusinessDate).IsRequired().HasColumnType("date");
        builder.Property(p => p.TimeZoneId).IsRequired();
    }
}
