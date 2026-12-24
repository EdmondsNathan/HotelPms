using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations.UpdateReservation;

public class UpdateReservationHandler(
    HotelPmsDbContext dbContext,
    RoomTypeAvailability availability,
    IValidator<UpdateReservationChanges> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<UpdateReservationChanges> _validator = validator;

    public async Task<ReservationResult<ReservationResponse>> HandleAsync(
        Guid reservationId,
        UpdateReservationChanges changes,
        CancellationToken cancellationToken)
    {
        // Validate Update Request
        var validation = await _validator.ValidateAsync(changes, cancellationToken);
        if (reservationId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "ReservationId", "Reservation Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        // Lock and Load Reservation
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        // Load the owned rates in a fresh snapshot after acquiring the reservation lock.
        var lockedIds = await _dbContext.Database
            .SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "Reservations"
                WHERE "Id" = {reservationId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
        if (lockedIds.Count == 0)
        {
            return new ReservationNotFound(
                $"Reservation {reservationId} was not found.");
        }

        var reservation = await _dbContext.Reservations.SingleAsync(
            reservation => reservation.Id == reservationId,
            cancellationToken);

        if (reservation.ReservationStatus != ReservationStatus.Upcoming)
        {
            return new ReservationConflict(
                $"Reservation status must be upcoming to update.");
        }

        // Resolve and Validate Stay Dates
        var dateIn = changes.DateIn ?? reservation.DateIn;
        var dateOut = changes.DateOut ?? reservation.DateOut;
        if (dateOut < dateIn)
        {
            return new ReservationValidationError(new ValidationResult(
            [
                new ValidationFailure(
                    nameof(changes.DateOut),
                    "Date Out cannot be earlier than Date In.")
            ]));
        }

        // Lock and Validate Room Type
        var roomTypeId = changes.RoomTypeId ?? reservation.RoomTypeId;

        var roomType = await availability.GetRoomTypeForUpdateAsync(
            roomTypeId,
            cancellationToken);
        if (roomType is null)
        {
            return new ReservationValidationError(new ValidationResult(
            [
                new ValidationFailure(
                    nameof(changes.RoomTypeId),
                    "Room type not found.")
            ]));
        }

        if (roomTypeId != reservation.RoomTypeId)
        {
            var originalRoomType = await _dbContext.RoomTypes.FindAsync(
                [reservation.RoomTypeId],
                cancellationToken);
            if (originalRoomType is null)
            {
                return new ReservationConflict(
                    "The reservation's current room type is no longer available.");
            }

            if (roomType.PropertyId != originalRoomType.PropertyId)
            {
                return new ReservationValidationError(new ValidationResult(
                [
                    new ValidationFailure(
                        nameof(changes.RoomTypeId),
                        "The room type must belong to the reservation's current property.")
                ]));
            }
        }

        // Update Stay When Dates or Room Type Change
        if (dateIn != reservation.DateIn
            || dateOut != reservation.DateOut
            || roomTypeId != reservation.RoomTypeId)
        {
            // Check Availability
            if (!await availability.IsRoomTypeAvailableAsync(
                roomTypeId, dateIn, dateOut, cancellationToken,
                excludedReservationId: reservation.Id))
            {
                return new ReservationConflict(
                    "The room type is unavailable for the requested dates");
            }

            // Preserve Existing Rates for the Same Room Type
            var rates = ReservationRates.Generate(dateIn, dateOut);
            if (roomTypeId == reservation.RoomTypeId)
            {
                var existingRates = reservation.Rates.ToDictionary(rate => rate.Date);
                for (var index = 0; index < rates.Count; index++)
                {
                    if (existingRates.TryGetValue(rates[index].Date, out var existingRate))
                    {
                        rates[index] = existingRate;
                    }
                }
            }

            reservation.UpdateStay(roomType, dateIn, dateOut, rates);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ReservationResponse.FromReservation(reservation);
    }
}
