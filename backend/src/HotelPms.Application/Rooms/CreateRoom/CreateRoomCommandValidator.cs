using FluentValidation;

namespace HotelPms.Application.Rooms.CreateRoom;

public class CreateRoomCommandValidator
    : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(x => x.RoomNumber)
            .ValidRoomNumber();

        RuleFor(x => x.HousekeepingStatus).IsInEnum();
    }
}
