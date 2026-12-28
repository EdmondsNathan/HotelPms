using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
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

        // Resolve Room Assignment
        var roomTypeChanged = roomTypeId != reservation.RoomTypeId;
        var inHouse = reservation.ReservationStatus == ReservationStatus.InHouse;
        var active = inHouse || reservation.ReservationStatus == ReservationStatus.Upcoming;
        var roomId = changes.RoomId ?? (roomTypeChanged ? null : reservation.RoomId);
        var room = roomId.HasValue
            ? await _dbContext.Rooms.FindAsync([roomId.Value], cancellationToken)
            : null;

        if (roomId.HasValue && (room is null || room.RoomTypeId != roomTypeId || room.PropertyId != roomType.PropertyId))
        {
            return InvalidChange(nameof(changes.RoomId), "Choose a room that matches the reservation's property and room type.");
        }

        if (room is null && (inHouse || (!active && reservation.RoomId.HasValue)))
        {
            return InvalidChange(nameof(changes.RoomId), "Choose a matching room to keep the reservation assigned.");
        }

        if (room is not null && reservation.RoomId is null
            && reservation.ReservationStatus is ReservationStatus.Cancelled or ReservationStatus.NoShow)
        {
            return InvalidChange(nameof(changes.RoomId), "There is no existing room assignment to correct.");
        }

        // Check Occupied Dates
        var datesChanged = dateIn != reservation.DateIn || dateOut != reservation.DateOut;
        var roomChanged = roomId != reservation.RoomId;
        if (active)
        {
            var businessDate = await _dbContext.Properties
                .Where(property => property.Id == roomType.PropertyId)
                .Select(property => property.BusinessDate)
                .SingleAsync(cancellationToken);
            if (inHouse && dateOut < businessDate)
            {
                return InvalidChange(nameof(changes.DateOut), "Departure cannot be before the property's business date for an In House reservation.");
            }

            var firstNight = dateIn < businessDate ? businessDate : dateIn;
            var lastNight = dateIn == dateOut ? dateIn : dateOut.AddDays(-1);
            if (firstNight <= lastNight)
            {
                if ((datesChanged || roomTypeChanged) && !await availability.IsRoomTypeAvailableAsync(
                    roomTypeId, firstNight, dateOut, cancellationToken, excludedReservationId: reservation.Id))
                {
                    return new ReservationConflict("The room type is unavailable for the requested dates");
                }

                // The room type lock serializes assignments to its rooms.
                if (room is not null && (datesChanged || roomChanged || roomTypeChanged)
                    && !await availability.IsRoomAvailableAsync(room.Id, firstNight, lastNight, reservation.Id, cancellationToken))
                {
                    return new ReservationConflict("The room is unavailable for the requested dates.");
                }
            }
        }

        // Save Stay
        if (datesChanged || roomTypeChanged || roomChanged)
        {
            var rates = datesChanged || roomTypeChanged
                ? GetUpdatedRates(reservation, dateIn, dateOut, roomTypeChanged)
                : reservation.Rates;
            reservation.UpdateStay(roomType, room, dateIn, dateOut, rates);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ReservationResponse.FromReservation(reservation);
    }

    private static ReservationValidationError InvalidChange(string field, string message) =>
        new(new ValidationResult([new ValidationFailure(field, message)]));

    private static ICollection<Rate> GetUpdatedRates(
        Reservation reservation, DateOnly dateIn, DateOnly dateOut, bool roomTypeChanged)
    {
        var rates = ReservationRates.Generate(dateIn, dateOut);
        if (roomTypeChanged)
        {
            return rates;
        }

        var existingRates = reservation.Rates.ToDictionary(rate => rate.Date);
        for (var index = 0; index < rates.Count; index++)
        {
            if (existingRates.TryGetValue(rates[index].Date, out var existingRate))
            {
                rates[index] = existingRate;
            }
        }

        return rates;
    }
}
