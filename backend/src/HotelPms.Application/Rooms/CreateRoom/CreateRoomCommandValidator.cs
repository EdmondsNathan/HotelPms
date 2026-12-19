using FluentValidation;
using HotelPms.Domain.Entities;

namespace HotelPms.Application.Rooms.CreateRoom;

public class CreateRoomCommandValidator
    : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.RoomNumber)
            .NotEmpty()
            .Must(number => number is null || number.Trim().Length <= Room.MaxRoomNumberLength)
            .WithMessage($"Room Number must be at most {Room.MaxRoomNumberLength} characters.");

        RuleFor(x => x.HousekeepingStatus).IsInEnum();
    }
}
