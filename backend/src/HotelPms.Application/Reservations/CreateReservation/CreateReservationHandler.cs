using System.Data;
using FluentValidation;
using HotelPms.Business.Reservations;
using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using HotelPms.Persistence.Reservations;
using Microsoft.EntityFrameworkCore;
using HotelPms.Persistence.Configurations.Entities;

namespace HotelPms.Application.Reservations.CreateReservation;

public class CreateReservationHandler(
    HotelPmsDbContext dbContext,
    RoomTypeInventoryLock inventoryLock,
    ReservationBooking booking,
    IValidator<CreateReservationCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateReservationCommand> _validator = validator;

    public async Task<ReservationResult<CreateReservationResponse>> HandleAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validate command
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        var stay = new StayDates(command.DateIn, command.DateOut);

        // Begin transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var guest = await _dbContext.Guests.FindAsync(
            [command.GuestId],
            cancellationToken);
        if (guest is null)
        {
            return new ReservationNotFound($"Guest {command.GuestId} was not found.", ReservationNotFoundReason.Guest);
        }

        // Hold the room type lock through availability check and commit to prevent overbooking
        var roomType = await inventoryLock.LockAsync(command.RoomTypeId, cancellationToken);

        if (roomType is null)
        {
            return new ReservationNotFound($"Room Type {command.RoomTypeId} was not found.", ReservationNotFoundReason.RoomType);
        }

        var businessDate = await _dbContext.Properties
            .Where(property => property.Id == roomType.PropertyId)
            .Select(property => property.BusinessDate)
            .SingleAsync(cancellationToken);
        var decision = await booking.EvaluateCreateAsync(roomType.Id, stay, businessDate, cancellationToken);
        if (decision is ReservationRejection rejection)
        {
            return rejection.ToResult<CreateReservationResponse>();
        }

        var approved = (ApprovedReservationCreate)decision.Value;
        var reservation = new Reservation(guest, roomType, stay.DateIn, stay.DateOut, approved.Rates);

        // Save reservation and commit transaction
        _dbContext.Reservations.Add(reservation);
        // EF rolls failed saves back to a savepoint in the booking transaction.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                break;
            }
            catch (DbUpdateException exception) when (
                attempt < 5 && ReservationConfiguration.IsConfirmationCodeCollision(exception.InnerException))
            {
                // The next insert asks PostgreSQL for another code.
            }
        }
        await transaction.CommitAsync(cancellationToken);

        return new CreateReservationResponse(reservation.Id, reservation.ConfirmationCode);
    }
}
