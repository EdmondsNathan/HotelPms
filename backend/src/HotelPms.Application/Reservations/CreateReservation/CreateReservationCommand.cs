namespace HotelPms.Application.Reservations.CreateReservation;

public record CreateReservationCommand
{
    // Properties
    public Guid GuestId { get; init; }
    public Guid PropertyId { get; init; }
    public Guid RoomTypeId { get; init; }
    public DateOnly DateIn { get; init; }
    public DateOnly DateOut { get; init; }
}
