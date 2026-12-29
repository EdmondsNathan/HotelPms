using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.RoomTypes.GetRoomType;

public class GetRoomTypeHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetRoomTypeQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetRoomTypeQuery> _validator = validator;

    public async Task<ResourceResult<RoomTypeResponse, RoomTypeValidationError, RoomTypeNotFound>> HandleAsync(
        GetRoomTypeQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new RoomTypeValidationError(validation);
        }

        // Construction
        var roomType = await _dbContext.RoomTypes.FindAsync(
            [query.Id], cancellationToken);
        if (roomType is null)
        {
            return new RoomTypeNotFound($"Room Type {query.Id} was not found.");
        }

        return RoomTypeResponse.FromRoomType(roomType);
    }
}
