namespace HotelPms.Application.Reservations.CreateReservation;

public record CreateReservationCommand
{
    // Properties
    public required Guid GuestId { get; init; }
    public required Guid RoomTypeId { get; init; }
    public required DateOnly DateIn { get; init; }
    public required DateOnly DateOut { get; init; }
}
