using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Business.Reservations;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using HotelPms.Persistence.Reservations;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations.UpdateReservation;

public class UpdateReservationHandler(
    HotelPmsDbContext dbContext,
    RoomTypeInventoryLock inventoryLock,
    ReservationBooking booking,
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

        // Resolve Proposed Dates
        var dateIn = changes.DateIn ?? reservation.DateIn;
        var dateOut = changes.DateOut ?? reservation.DateOut;
        if (!StayDates.AreInOrder(dateIn, dateOut))
        {
            return ReservationRejection.CheckoutBeforeCheckIn.ToResult<ReservationResponse>();
        }

        var stay = new StayDates(dateIn, dateOut);

        // Load Inventory Facts
        var roomTypeId = changes.RoomTypeId ?? reservation.RoomTypeId;
        var roomType = await inventoryLock.LockAsync(roomTypeId, cancellationToken);
        if (roomType is null)
        {
            return new ReservationNotFound(
                $"Room Type {roomTypeId} was not found.", ReservationNotFoundReason.RoomType);
        }

        var originalRoomType = roomTypeId == reservation.RoomTypeId
            ? roomType
            : await _dbContext.RoomTypes.FindAsync([reservation.RoomTypeId], cancellationToken);
        if (originalRoomType is null)
        {
            return new ReservationConflict(
                "The reservation's current room type is no longer available.",
                ReservationConflictReason.CurrentRoomTypeUnavailable);
        }

        var roomId = changes.IsRoomIdSpecified
            ? changes.RoomId
            : roomTypeId == reservation.RoomTypeId ? reservation.RoomId : null;
        var room = roomId.HasValue
            ? await _dbContext.Rooms.FindAsync([roomId.Value], cancellationToken)
            : null;
        var businessDate = await _dbContext.Properties
            .Where(property => property.Id == roomType.PropertyId)
            .Select(property => property.BusinessDate)
            .SingleAsync(cancellationToken);

        // Apply Approved Update
        var decision = await booking.EvaluateUpdateAsync(
            reservation, stay, roomType, originalRoomType.PropertyId, roomId, room,
            changes.IsRoomIdSpecified && !roomId.HasValue, businessDate, cancellationToken);
        if (decision is ReservationRejection rejection)
        {
            return rejection.ToResult<ReservationResponse>();
        }

        var approved = (ApprovedReservationUpdate)decision.Value;
        if (approved.Changed)
        {
            reservation.UpdateStay(roomType, room, approved.Stay.DateIn, approved.Stay.DateOut, approved.Rates);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ReservationResponse.FromReservation(reservation);
    }
}
