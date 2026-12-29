using FluentValidation;

namespace HotelPms.Application.Rooms.UpdateRoom;

public class UpdateRoomChangesValidator
    : AbstractValidator<UpdateRoomChanges>
{
    public UpdateRoomChangesValidator()
    {
        RuleFor(x => x.RoomNumber)
            .ValidRoomNumber()
            .When(x => x.RoomNumber is not null);

        RuleFor(x => x.HousekeepingStatus).IsInEnum();
    }
}
