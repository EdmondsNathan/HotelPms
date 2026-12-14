namespace HotelPms.Domain.Entities;

public class Property
{
    // Constants
    public const int MaxNameLength = 100;

    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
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

    // Ef Core Constructor
    private Property() { }
}
