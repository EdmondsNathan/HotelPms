namespace HotelPms.Application.Reservations.UpdateReservation;

public sealed record UpdateReservationCommand
{
    // Properties
    public Guid ReservationId { get; init; }
    public DateOnly? DateIn { get; init; }
    public DateOnly? DateOut { get; init; }
    public Guid? RoomTypeId { get; init; }
}
