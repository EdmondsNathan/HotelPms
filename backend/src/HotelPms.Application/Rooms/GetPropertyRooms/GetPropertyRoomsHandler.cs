using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Rooms.GetPropertyRooms;

public class GetPropertyRoomsHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetPropertyRoomsQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetPropertyRoomsQuery> _validator = validator;

    public async Task<ResourceResult<RoomResponse[], RoomValidationError, RoomNotFound>> HandleAsync(
        GetPropertyRoomsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new RoomValidationError(validation);
        }

        if (!await _dbContext.Properties.AnyAsync(property => property.Id == query.Id, cancellationToken))
        {
            return new RoomNotFound($"Property {query.Id} was not found.");
        }

        // Construction
        var rooms = await _dbContext.Rooms.AsNoTracking()
            .Where(room => room.PropertyId == query.Id)
            .OrderBy(room => room.RoomNumber)
            .ThenBy(room => room.Id)
            .ToArrayAsync(cancellationToken);

        return rooms.Select(RoomResponse.FromRoom).ToArray();
    }
}
