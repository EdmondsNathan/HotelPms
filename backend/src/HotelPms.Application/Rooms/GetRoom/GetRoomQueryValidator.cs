using FluentValidation;

namespace HotelPms.Application.Rooms.GetRoom;

public class GetRoomQueryValidator
    : AbstractValidator<GetRoomQuery>
{
    public GetRoomQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
