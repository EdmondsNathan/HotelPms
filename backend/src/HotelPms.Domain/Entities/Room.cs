using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Room
{
    // Constructors
    // Todo: Update Constructor
    public Room(HousekeepingStatus housekeepingStatus, RoomType roomType)
    {
       ArgumentNullException.ThrowIfNull(roomType);
       if (!Enum.IsDefined(housekeepingStatus))
       {
           throw new ArgumentOutOfRangeException(nameof(housekeepingStatus));
       }

        Id = Guid.NewGuid();
        HousekeepingStatus = housekeepingStatus;
        RoomType = roomType;
    }

    // Ef Core Constructor
    private Room() { }

    // Primary Key
    public Guid Id { get; private set; }

    // Foreign Keys
    public Guid PropertyId { get; private set; }
    public Guid RoomTypeId { get; private set; }

    // Navigation Properties
    public RoomType RoomType { get; private set; } = null!;
    public Property Property { get; private set; } = null!;
    public ICollection<Reservation> Rooms { get; private set; } = [];

    // Enums
    public HousekeepingStatus HousekeepingStatus { get; private set; }
}
