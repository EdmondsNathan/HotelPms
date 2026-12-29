using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Rooms.GetRoomTypeRooms;

public class GetRoomTypeRoomsHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetRoomTypeRoomsQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetRoomTypeRoomsQuery> _validator = validator;

    public async Task<ResourceResult<RoomResponse[], RoomValidationError, RoomNotFound>> HandleAsync(
        GetRoomTypeRoomsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new RoomValidationError(validation);
        }

        if (!await _dbContext.RoomTypes.AnyAsync(roomType => roomType.Id == query.Id, cancellationToken))
        {
            return new RoomNotFound($"Room Type {query.Id} was not found.");
        }

        // Construction
        var rooms = await _dbContext.Rooms.AsNoTracking()
            .Where(room => room.RoomTypeId == query.Id)
            .OrderBy(room => room.RoomNumber)
            .ThenBy(room => room.Id)
            .ToArrayAsync(cancellationToken);

        return rooms.Select(RoomResponse.FromRoom).ToArray();
    }
}
