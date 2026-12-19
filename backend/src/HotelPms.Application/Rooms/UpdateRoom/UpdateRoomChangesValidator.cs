using FluentValidation;
using HotelPms.Domain.Entities;

namespace HotelPms.Application.Rooms.UpdateRoom;

public class UpdateRoomChangesValidator
    : AbstractValidator<UpdateRoomChanges>
{
    public UpdateRoomChangesValidator()
    {
        RuleFor(x => x.RoomNumber)
            .NotEmpty()
            .Must(number => number is null || number.Trim().Length <= Room.MaxRoomNumberLength)
            .WithMessage($"Room Number must be at most {Room.MaxRoomNumberLength} characters.")
            .When(x => x.RoomNumber is not null);

        RuleFor(x => x.HousekeepingStatus).IsInEnum();
    }
}
