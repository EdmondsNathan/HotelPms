using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;

namespace HotelPms.Application.Rooms;

public record RoomResponse
{
    // Identity
    public required Guid Id { get; init; }

    // Scalar Properties
    public required string RoomNumber { get; init; }
    public required HousekeepingStatus HousekeepingStatus { get; init; }

    // Relationships
    public required Guid RoomTypeId { get; init; }
    public required Guid PropertyId { get; init; }

    internal static RoomResponse FromRoom(Room room) => new()
    {
        Id = room.Id,
        RoomNumber = room.RoomNumber,
        HousekeepingStatus = room.HousekeepingStatus,
        RoomTypeId = room.RoomTypeId,
        PropertyId = room.PropertyId
    };
}
