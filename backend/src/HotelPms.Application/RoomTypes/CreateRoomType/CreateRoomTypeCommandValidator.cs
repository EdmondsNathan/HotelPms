using FluentValidation;
using HotelPms.Domain.Entities;

namespace HotelPms.Application.RoomTypes.CreateRoomType;

public class CreateRoomTypeCommandValidator
    : AbstractValidator<CreateRoomTypeCommand>
{
    public CreateRoomTypeCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(RoomType.MaxNameLength);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(RoomType.MaxDescriptionLength);

        RuleFor(x => x.MaxOccupancy).GreaterThan(0);
    }
}
