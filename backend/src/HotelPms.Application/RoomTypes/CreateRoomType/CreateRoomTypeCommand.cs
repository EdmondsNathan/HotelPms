using System.ComponentModel.DataAnnotations;

namespace HotelPms.Application.RoomTypes.CreateRoomType;

public record CreateRoomTypeCommand
{
    [Required]
    public required string Name { get; init; }

    [Required]
    public required string Description { get; init; }

    [Required]
    public int MaxOccupancy { get; init; }
}
