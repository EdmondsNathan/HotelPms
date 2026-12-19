using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Room
{
    // Constants
    public const int MaxRoomNumberLength = 20;

    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public string RoomNumber { get; private set; } = null!;
    public HousekeepingStatus HousekeepingStatus { get; private set; }

    // Relationships
    public Guid RoomTypeId { get; private set; }
    public RoomType RoomType { get; private set; } = null!;

    public Guid PropertyId { get; private set; }
    public Property Property { get; private set; } = null!;

    // Constructors
    public Room(
        string roomNumber,
        HousekeepingStatus housekeepingStatus,
        RoomType roomType, Property property)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(roomNumber);
        roomNumber = roomNumber.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(roomNumber.Length, MaxRoomNumberLength, nameof(roomNumber));
        ArgumentNullException.ThrowIfNull(roomType);
        ArgumentNullException.ThrowIfNull(property);

        if (roomType.PropertyId != property.Id)
        {
            throw new ArgumentException("RoomType must belong to property.", nameof(roomType));
        }

        if (!Enum.IsDefined(housekeepingStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(housekeepingStatus));
        }

        // Construction
        Id = Guid.CreateVersion7();
        RoomNumber = roomNumber;
        HousekeepingStatus = housekeepingStatus;
        RoomType = roomType;
        RoomTypeId = roomType.Id;
        Property = property;
        PropertyId = property.Id;
    }

    // Ef Core Constructor
    private Room() { }
}
