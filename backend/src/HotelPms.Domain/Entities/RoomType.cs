namespace HotelPms.Domain.Entities;

public class RoomType
{
    // Constants
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 500;

    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int MaxOccupancy { get; private set; }

    // Relationships
    public Guid PropertyId { get; private set; }
    public Property Property { get; private set; } = null!;

    // Constructors
    public RoomType(
        Property property,
        string name,
        string description,
        int maxOccupancy)
    {
        // Validation
        ArgumentNullException.ThrowIfNull(property);
        UpdateDetails(name, description, maxOccupancy);

        // Construction
        // Primary Key
        Id = Guid.CreateVersion7();

        // Relationships
        Property = property;
        PropertyId = property.Id;
    }

    // Ef Core Constructor
    private RoomType() { }

    // Methods
    public void UpdateDetails(string name, string description, int maxOccupancy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxOccupancy);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, MaxNameLength, nameof(name));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(description.Length, MaxDescriptionLength, nameof(description));

        Name = name;
        Description = description;
        MaxOccupancy = maxOccupancy;
    }
}
