using FluentValidation;

namespace HotelPms.Application.RoomTypes.UpdateRoomType;

public class UpdateRoomTypeChangesValidator
    : AbstractValidator<UpdateRoomTypeChanges>
{
    public UpdateRoomTypeChangesValidator()
    {
        RuleFor(x => x.Name)
            .RoomTypeName()
            .When(x => x.Name is not null);

        RuleFor(x => x.Description)
            .RoomTypeDescription()
            .When(x => x.Description is not null);

        RuleFor(x => x.MaxOccupancy)
            .RoomTypeOccupancy()
            .When(x => x.MaxOccupancy.HasValue);
    }
}
