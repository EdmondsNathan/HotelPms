using System.ComponentModel.DataAnnotations;

namespace HotelPms.Application.Reservations.CreateReservation;

public record CreateReservationCommand
{
    [Required]
    public Guid GuestId { get; init; }

    [Required]
    public Guid RoomTypeId { get; init; }

    [Required]
    public DateOnly DateIn { get; init; }

    [Required]
    public DateOnly DateOut { get; init; }
}
