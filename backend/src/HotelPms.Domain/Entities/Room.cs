using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Room
{
    // Identity
    public Guid Id { get; private set; }

    // Relationships
    public Guid RoomTypeId { get; private set; }
    public RoomType RoomType { get; private set; } = null!;

    public Guid PropertyId { get; private set; }
    public Property Property { get; private set; } = null!;

    // Scalar Properties
    public HousekeepingStatus HousekeepingStatus { get; private set; }

    // Constructors
    // Todo: Update constructor
    public Room(HousekeepingStatus housekeepingStatus, RoomType roomType)
    {
        ArgumentNullException.ThrowIfNull(roomType);
        if (!Enum.IsDefined(housekeepingStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(housekeepingStatus));
        }

        Id = Guid.CreateVersion7();
        HousekeepingStatus = housekeepingStatus;
        RoomType = roomType;
    }

    // Ef Core Constructor
    private Room() { }
}
