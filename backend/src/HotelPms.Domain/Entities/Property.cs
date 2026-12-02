namespace HotelPms.Domain.Entities;

public class Property
{
    // Constants
    public const int MaxNameLength = 100;

    // Primary Keys
    public Guid Id { get; private set; }

    // Value Objects
    public string Name { get; private set; } = null!;

    // Constructors
    // Todo: Update constructor
    public Property(string name/*, ICollection<Room>? rooms = null, ICollection<Employee>? employees = null, ICollection<Reservation>? reservations = null*/)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, MaxNameLength, nameof(name));

        // Construction
        Id = Guid.CreateVersion7();
        Name = name;
        // Rooms = rooms?.ToList() ?? [];
        // Employees = employees?.ToList() ?? [];
        // Reservations = reservations?.ToList() ?? [];
    }

    private Property() { } // Used by EF Core
}
