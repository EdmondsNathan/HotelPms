using HotelPms.Domain.Enums;

namespace HotelPms.Application.Rooms.UpdateRoom;

public sealed record UpdateRoomChanges
{
    public string? RoomNumber { get; init; }
    public HousekeepingStatus? HousekeepingStatus { get; init; }
}
