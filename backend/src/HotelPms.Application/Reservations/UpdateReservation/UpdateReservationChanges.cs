using System.Text.Json.Serialization;

namespace HotelPms.Application.Reservations.UpdateReservation;

public sealed record UpdateReservationChanges
{
    public DateOnly? DateIn { get; init; }
    public DateOnly? DateOut { get; init; }
    public Guid? RoomTypeId { get; init; }
    private readonly Guid? _roomId;

    [JsonIgnore]
    public bool IsRoomIdSpecified { get; private init; }

    public Guid? RoomId
    {
        get => _roomId;
        init
        {
            _roomId = value;
            IsRoomIdSpecified = true;
        }
    }
}
