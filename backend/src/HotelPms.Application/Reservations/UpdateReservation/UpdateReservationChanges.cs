namespace HotelPms.Application.Reservations.UpdateReservation;

public sealed record UpdateReservationChanges
{
    public DateOnly? DateIn { get; init; }
    public DateOnly? DateOut { get; init; }
    public Guid? RoomTypeId { get; init; }
    public Guid? RoomId { get; init; }
}
