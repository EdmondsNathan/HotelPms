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
    public Property(string name)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, MaxNameLength, nameof(name));

        // Construction
        Id = Guid.CreateVersion7();
        Name = name;
    }

    private Property() { } // Used by EF Core
}
