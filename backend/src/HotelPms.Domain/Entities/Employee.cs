using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Employee
{
    // Primary Key 
    public Guid Id { get; private set; }

    // Relationships
    public Guid PropertyId { get; private set; }

    // Value Objects
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;

    // Enums
    public EmployeeRole EmployeeRole { get; private set; }

    // Constructors
    // Todo: Update constructor
    public Employee(string firstName, string lastName, EmployeeRole employeeRole)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        if (!Enum.IsDefined(employeeRole))
        {
            throw new ArgumentOutOfRangeException(nameof(employeeRole));
        }

        // Construction
        Id = Guid.NewGuid();
        FirstName = firstName;
        LastName = lastName;
        EmployeeRole = employeeRole;
    }

    // Ef Core constructor
    private Employee() { } 
}
