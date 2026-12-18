namespace HotelPms.Application.RoomTypes.UpdateRoomType;

public sealed record UpdateRoomTypeChanges
{
    public string? Name { get; init; }
    public string? Description { get; init; }
    public int? MaxOccupancy { get; init; }
}
