namespace HotelPms.Domain.Entities;

public class RoomType
{
    // Constructors
    public RoomType(string name, string description, int maxOccupancy)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxOccupancy);

        Id = Guid.NewGuid();
        Name = name;
        Description = description;
        MaxOccupancy = maxOccupancy;
    }

    private RoomType() { } // Used by EF Core

    // Primary Key
    public Guid Id { get; private set; }

    // Value Objects
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int MaxOccupancy { get; private set; }

}
