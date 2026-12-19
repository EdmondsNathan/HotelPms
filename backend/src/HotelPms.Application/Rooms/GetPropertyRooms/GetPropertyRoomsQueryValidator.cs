using FluentValidation;

namespace HotelPms.Application.Rooms.GetPropertyRooms;

public class GetPropertyRoomsQueryValidator
    : AbstractValidator<GetPropertyRoomsQuery>
{
    public GetPropertyRoomsQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
