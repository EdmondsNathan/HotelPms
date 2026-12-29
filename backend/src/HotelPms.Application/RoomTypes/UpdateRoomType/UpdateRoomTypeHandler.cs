using System.Data;
using FluentValidation;
using HotelPms.Application.Common;
using FluentValidation.Results;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.RoomTypes.UpdateRoomType;

public class UpdateRoomTypeHandler(
    HotelPmsDbContext dbContext,
    IValidator<UpdateRoomTypeChanges> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<UpdateRoomTypeChanges> _validator = validator;

    public async Task<ResourceResult<RoomTypeResponse, RoomTypeValidationError, RoomTypeNotFound>> HandleAsync(
        Guid roomTypeId,
        UpdateRoomTypeChanges changes,
        CancellationToken cancellationToken)
    {
        // Validation
        var validation = await _validator.ValidateAsync(changes, cancellationToken);
        if (roomTypeId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "RoomTypeId", "Room Type Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new RoomTypeValidationError(validation);
        }

        // Begin Transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // Acquire Room Type Lock
        var roomType = (await _dbContext.RoomTypes
            .FromSql($"""
                SELECT *
                FROM "RoomTypes"
                WHERE "Id" = {roomTypeId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken))
            .SingleOrDefault();
        if (roomType is null)
        {
            return new RoomTypeNotFound($"Room Type {roomTypeId} was not found.");
        }

        // Apply changes
        var name = changes.Name ?? roomType.Name;
        var description = changes.Description ?? roomType.Description;
        var maxOccupancy = changes.MaxOccupancy ?? roomType.MaxOccupancy;

        if (name != roomType.Name || description != roomType.Description || maxOccupancy != roomType.MaxOccupancy)
        {
            roomType.UpdateDetails(name, description, maxOccupancy);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        // Commit Transaction
        await transaction.CommitAsync(cancellationToken);
        return RoomTypeResponse.FromRoomType(roomType);
    }
}
