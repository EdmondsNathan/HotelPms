using FluentValidation;
using HotelPms.Application.Common;
using FluentValidation.Results;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.RoomTypes.CreateRoomType;

public class CreateRoomTypeHandler(
    HotelPmsDbContext dbContext,
    IValidator<CreateRoomTypeCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateRoomTypeCommand> _validator = validator;

    public async Task<ResourceResult<Guid, RoomTypeValidationError, RoomTypeNotFound>> HandleAsync(
        Guid propertyId,
        CreateRoomTypeCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (propertyId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "PropertyId", "Property Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new RoomTypeValidationError(validation);
        }

        // Construction
        var property = await _dbContext.Properties.FindAsync(
            [propertyId], cancellationToken);
        if (property is null)
        {
            return new RoomTypeNotFound($"Property {propertyId} was not found.");
        }

        var roomType = new RoomType(property, command.Name, command.Description, command.MaxOccupancy);

        // Persistence
        _dbContext.RoomTypes.Add(roomType);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return roomType.Id;
    }
}
