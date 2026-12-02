namespace HotelPms.Domain.Entities;

public class RoomType
{
    // Primary Key
    public Guid Id { get; private set; }

    // Relationships
    public Guid PropertyId { get; private set; }
    public Property Property { get; private set; } = null!;

    // Value Objects
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int MaxOccupancy { get; private set; }

    // Constructors
    // Todo: Update constructor
    public RoomType(
            Property property,
            string name, string description, int maxOccupancy)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxOccupancy);

        // Construction
        // Primary Key
        Id = Guid.CreateVersion7();

        // Relationships
        Property = property;
        PropertyId = property.Id;

        // Value Objects
        Name = name;
        Description = description;
        MaxOccupancy = maxOccupancy;
    }

    // Ef Core Constructor
    private RoomType() { }
}
