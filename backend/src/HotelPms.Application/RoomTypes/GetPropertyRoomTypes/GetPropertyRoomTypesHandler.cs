using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.RoomTypes.GetPropertyRoomTypes;

public class GetPropertyRoomTypesHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetPropertyRoomTypesQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetPropertyRoomTypesQuery> _validator = validator;

    public async Task<ResourceResult<RoomTypeResponse[], RoomTypeValidationError, RoomTypeNotFound>> HandleAsync(
        GetPropertyRoomTypesQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new RoomTypeValidationError(validation);
        }

        if (!await _dbContext.Properties.AnyAsync(property => property.Id == query.Id, cancellationToken))
        {
            return new RoomTypeNotFound($"Property {query.Id} was not found.");
        }

        // Construction
        var roomTypes = await _dbContext.RoomTypes.AsNoTracking()
            .Where(roomType => roomType.PropertyId == query.Id)
            .OrderBy(roomType => roomType.Name)
            .ThenBy(roomType => roomType.Id)
            .ToArrayAsync(cancellationToken);

        return roomTypes.Select(RoomTypeResponse.FromRoomType).ToArray();
    }
}
