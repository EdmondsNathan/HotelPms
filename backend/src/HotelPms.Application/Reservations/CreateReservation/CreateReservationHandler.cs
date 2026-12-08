using System.Data;
using FluentValidation;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations.CreateReservation;

public class CreateReservationHandler(
    HotelPmsDbContext dbContext,
    RoomTypeAvailability availability,
    IValidator<CreateReservationCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateReservationCommand> _validator = validator;

    public async Task<ReservationResult<Guid>> HandleAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validate command
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        // Begin transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var guest = await _dbContext.Guests.FindAsync(
            [command.GuestId],
            cancellationToken);
        if (guest is null)
        {
            return new ReservationNotFound($"Guest {command.GuestId} was not found.");
        }

        // Hold the room type lock through availability check and commit to prevent overbooking
        var roomType = await availability.GetRoomTypeForUpdateAsync(command.RoomTypeId, cancellationToken);

        if (roomType is null)
        {
            return new ReservationNotFound($"Room Type {command.RoomTypeId} was not found.");
        }

        if (!await availability.IsRoomTypeAvailableAsync(
            command.RoomTypeId, command.DateIn, command.DateOut, cancellationToken))
        {
            return new ReservationConflict(
                "The room type is unavailable for the requested dates");
        }

        var reservation = new Reservation(
            guest,
            roomType,
            command.DateIn,
            command.DateOut,
            ReservationRates.Generate(command.DateIn, command.DateOut));

        // Save reservation and commit transaction
        _dbContext.Reservations.Add(reservation);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return reservation.Id;
    }
}
