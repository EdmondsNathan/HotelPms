using HotelPms.Domain.Enums;

namespace HotelPms.Domain.Entities;

public class Room
{
    public Guid Id { get; private set; }

    public HousekeepingStatus HousekeepingStatus { get; private set; }

    public Guid RoomTypeId { get; private set; }

    public RoomType RoomType { get; private set; } = null!;

    public Guid PropertyId { get; private set; }

    public Property Property { get; private set; }

    private Room() { } // Used by EF Core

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
}
