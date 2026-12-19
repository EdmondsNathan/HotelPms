using FluentValidation;

namespace HotelPms.Application.RoomTypes.GetPropertyRoomTypes;

public class GetPropertyRoomTypesQueryValidator
    : AbstractValidator<GetPropertyRoomTypesQuery>
{
    public GetPropertyRoomTypesQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
