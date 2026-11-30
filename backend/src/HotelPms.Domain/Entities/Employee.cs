using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Employee
{
    // Constructors
    public Employee(string firstName, string lastName, EmployeeRole employeeRole)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        if (!Enum.IsDefined(employeeRole))
        {
            throw new ArgumentOutOfRangeException(nameof(employeeRole));
        }

        Id = Guid.NewGuid();
        FirstName = firstName;
        LastName = lastName;
        EmployeeRole = employeeRole;
    }

    // Used by EF Core
    private Employee() { } 

    //Primary Key 
    public Guid Id { get; private set; }

    // Value Objects
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;

    // Enums
    public EmployeeRole EmployeeRole { get; private set; }

}
