using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Employee
{
    // Constructors
    // Todo: Update constructor with Property and PropertyId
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

    // Primary Key 
    public Guid Id { get; private set; }

    // Foreign Keys
    public Guid PropertyId { get; private set; }

    // Navigation Properties
    public Property Property { get; private set; } = null!;

    // Value Objects
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;

    // Enums
    public EmployeeRole EmployeeRole { get; private set; }

}
