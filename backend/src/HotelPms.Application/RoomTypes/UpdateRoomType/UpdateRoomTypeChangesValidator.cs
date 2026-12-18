using FluentValidation;
using HotelPms.Domain.Entities;

namespace HotelPms.Application.RoomTypes.UpdateRoomType;

public class UpdateRoomTypeChangesValidator
    : AbstractValidator<UpdateRoomTypeChanges>
{
    public UpdateRoomTypeChangesValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(RoomType.MaxNameLength)
            .When(x => x.Name is not null);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(RoomType.MaxDescriptionLength)
            .When(x => x.Description is not null);

        RuleFor(x => x.MaxOccupancy)
            .GreaterThan(0)
            .When(x => x.MaxOccupancy.HasValue);
    }
}
