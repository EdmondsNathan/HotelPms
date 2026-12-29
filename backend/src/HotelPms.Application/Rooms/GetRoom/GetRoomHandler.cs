using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Rooms.GetRoom;

public class GetRoomHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetRoomQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetRoomQuery> _validator = validator;

    public async Task<ResourceResult<RoomResponse, RoomValidationError, RoomNotFound>> HandleAsync(
        GetRoomQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new RoomValidationError(validation);
        }

        // Construction
        var room = await _dbContext.Rooms.FindAsync([query.Id], cancellationToken);
        if (room is null)
        {
            return new RoomNotFound($"Room {query.Id} was not found.");
        }

        return RoomResponse.FromRoom(room);
    }
}
