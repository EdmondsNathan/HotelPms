using FluentValidation;

namespace HotelPms.Application.RoomTypes.CreateRoomType;

public class CreateRoomTypeCommandValidator
    : AbstractValidator<CreateRoomTypeCommand>
{
    public CreateRoomTypeCommandValidator()
    {
        RuleFor(x => x.Name)
            .RoomTypeName();

        RuleFor(x => x.Description)
            .RoomTypeDescription();

        RuleFor(x => (int?)x.MaxOccupancy).RoomTypeOccupancy();
    }
}
