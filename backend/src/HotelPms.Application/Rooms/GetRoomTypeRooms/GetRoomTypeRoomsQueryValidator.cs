using FluentValidation;

namespace HotelPms.Application.Rooms.GetRoomTypeRooms;

public class GetRoomTypeRoomsQueryValidator
    : AbstractValidator<GetRoomTypeRoomsQuery>
{
    public GetRoomTypeRoomsQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
