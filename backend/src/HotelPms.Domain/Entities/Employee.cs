using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Domain.Entities;

public class Employee
{
    // Identity
    public Guid Id { get; private set; }

    // Relationships
    public Guid PropertyId { get; private set; }

    // Scalar Properties
    public EmployeeRole EmployeeRole { get; private set; }

    // Value Objects
    public Name Name { get; private set; } = null!;

    // Constructors
    public Employee(Guid propertyId, Name name, EmployeeRole employeeRole)
    {
        // Validation
        if (propertyId == Guid.Empty)
        {
            throw new ArgumentException("PropertyId cannot be empty.", nameof(propertyId));
        }

        ArgumentNullException.ThrowIfNull(name);

        if (!Enum.IsDefined(employeeRole))
        {
            throw new ArgumentOutOfRangeException(nameof(employeeRole));
        }

        // Construction
        Id = Guid.CreateVersion7();
        PropertyId = propertyId;
        Name = name;
        EmployeeRole = employeeRole;
    }

    // Ef Core constructor
    private Employee() { }
}
