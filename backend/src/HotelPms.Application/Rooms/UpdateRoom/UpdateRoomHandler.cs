using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HotelPms.Application.Rooms.UpdateRoom;

public class UpdateRoomHandler(
    HotelPmsDbContext dbContext,
    IValidator<UpdateRoomChanges> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<UpdateRoomChanges> _validator = validator;

    public async Task<RoomResult<RoomResponse>> HandleAsync(
        Guid roomId,
        UpdateRoomChanges changes,
        CancellationToken cancellationToken)
    {
        // Validation
        var validation = await _validator.ValidateAsync(changes, cancellationToken);
        if (roomId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "RoomId", "Room Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new RoomValidationError(validation);
        }

        // Begin Transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // Acquire Room Lock
        var room = (await _dbContext.Rooms
            .FromSql($"""
                SELECT *
                FROM "Rooms"
                WHERE "Id" = {roomId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken))
            .SingleOrDefault();
        if (room is null)
        {
            return new RoomNotFound($"Room {roomId} was not found.");
        }

        // Apply Changes
        var roomNumber = changes.RoomNumber?.Trim() ?? room.RoomNumber;
        var housekeepingStatus = changes.HousekeepingStatus ?? room.HousekeepingStatus;

        try
        {
            if (roomNumber != room.RoomNumber || housekeepingStatus != room.HousekeepingStatus)
            {
                room.UpdateDetails(roomNumber, housekeepingStatus);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Rooms_PropertyId_RoomNumber"
        })
        {
            return new RoomConflict($"Room number {room.RoomNumber} already exists at this property.");
        }

        return RoomResponse.FromRoom(room);
    }
}
