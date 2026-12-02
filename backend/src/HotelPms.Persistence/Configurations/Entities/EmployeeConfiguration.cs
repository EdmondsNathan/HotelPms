using HotelPms.Domain.Entities;
using HotelPms.Persistence.Configurations.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        // Identity
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        // Scalar Properties
        builder.Property(e => e.EmployeeRole);

        // Value Objects
        builder.ComplexProperty(e => e.Name, name => name.ConfigureName());

        // Relationships
        builder.HasOne<Property>()
            .WithMany()
            .HasForeignKey(e => e.PropertyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
