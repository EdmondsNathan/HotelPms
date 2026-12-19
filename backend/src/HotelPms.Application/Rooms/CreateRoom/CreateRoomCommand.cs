using System.ComponentModel.DataAnnotations;
using HotelPms.Domain.Enums;

namespace HotelPms.Application.Rooms.CreateRoom;

public record CreateRoomCommand
{
    [Required]
    public required string RoomNumber { get; init; }

    [Required]
    public HousekeepingStatus HousekeepingStatus { get; init; }
}
