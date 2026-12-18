using FluentValidation;

namespace HotelPms.Application.RoomTypes.GetRoomType;

public class GetRoomTypeQueryValidator
    : AbstractValidator<GetRoomTypeQuery>
{
    public GetRoomTypeQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
