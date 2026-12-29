using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Persistence.Reservations;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Rooms.CreateRoom;

public class CreateRoomHandler(
    HotelPmsDbContext dbContext,
    RoomTypeInventoryLock inventoryLock,
    IValidator<CreateRoomCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateRoomCommand> _validator = validator;

    public async Task<RoomResult<Guid>> HandleAsync(
        Guid roomTypeId,
        CreateRoomCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (roomTypeId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "RoomTypeId", "Room Type Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new RoomValidationError(validation);
        }

        // Begin Transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // Acquire the same room type lock used by reservation availability checks.
        var roomType = await inventoryLock.LockAsync(roomTypeId, cancellationToken);
        if (roomType is null)
        {
            return new RoomNotFound($"Room Type {roomTypeId} was not found.");
        }

        // Construction
        await _dbContext.Entry(roomType).Reference(x => x.Property).LoadAsync(cancellationToken);
        var room = new Room(
            command.RoomNumber, command.HousekeepingStatus, roomType, roomType.Property);

        // Persistence
        _dbContext.Rooms.Add(room);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (RoomNumberRules.IsDuplicate(exception))
        {
            return RoomNumberRules.Duplicate(room.RoomNumber);
        }

        return room.Id;
    }
}
