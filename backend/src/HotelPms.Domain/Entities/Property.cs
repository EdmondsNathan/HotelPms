namespace HotelPms.Domain.Entities;

public class Property
{
    // Constructors
    // Todo: Update constructor
    public Property(string name/*, ICollection<Room>? rooms = null, ICollection<Employee>? employees = null, ICollection<Reservation>? reservations = null*/)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // Construction
        Id = Guid.NewGuid();
        Name = name;
        // Rooms = rooms?.ToList() ?? [];
        // Employees = employees?.ToList() ?? [];
        // Reservations = reservations?.ToList() ?? [];
    }

    private Property() { } // Used by EF Core

    // Primary Keys
    public Guid Id { get; private set; }

    // Navigation Properties
    public ICollection<Room> Rooms { get; private set; } = [];
    public ICollection<Employee> Employees { get; private set; } = [];
    public ICollection<Reservation> Reservations { get; private set; } = [];

    // Value Objects
    public string Name { get; private set; } = null!;
}
