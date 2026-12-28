using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations;

public sealed class RoomTypeAvailability(HotelPmsDbContext dbContext)
{
    public async Task<RoomType?> GetRoomTypeForUpdateAsync(
        Guid roomTypeId,
        CancellationToken cancellationToken)
    {
        return (await dbContext.RoomTypes
            .FromSql($"""
                SELECT *
                FROM "RoomTypes"
                WHERE "Id" = {roomTypeId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken))
            .SingleOrDefault();
    }

    public async Task<bool> IsRoomTypeAvailableAsync(
        Guid roomTypeId,
        DateOnly dateIn,
        DateOnly dateOut,
        CancellationToken cancellationToken,
        Guid? excludedReservationId = null)
    {
        // Count Rooms in Room Type
        var roomCount = await dbContext.Rooms.CountAsync(
            room => room.RoomTypeId == roomTypeId,
            cancellationToken);

        if (roomCount == 0)
        {
            return false;
        }

        // Check Capacity by Occupied Date
        var lastOccupiedDate = dateIn == dateOut
            ? dateIn
            : dateOut.AddDays(-1);

        var fullyBooked = await dbContext.Reservations
            .Where(reservation => reservation.RoomTypeId == roomTypeId
                && (excludedReservationId == null || reservation.Id != excludedReservationId)
                && (reservation.ReservationStatus == ReservationStatus.Upcoming
                    || reservation.ReservationStatus == ReservationStatus.InHouse))
            // Reservation has one rate per occupied date,
            // so counting rates gives the booked room count for that date
            .SelectMany(reservation => reservation.Rates)
            .Where(rate => rate.Date >= dateIn && rate.Date <= lastOccupiedDate)
            .GroupBy(rate => rate.Date)
            .AnyAsync(night => night.Count() >= roomCount, cancellationToken);

        return !fullyBooked;
    }

    public async Task<bool> IsRoomAvailableAsync(
        Guid roomId, DateOnly firstNight, DateOnly lastNight, Guid excludedReservationId,
        CancellationToken cancellationToken)
    {
        return !await dbContext.Reservations.AnyAsync(reservation =>
            reservation.RoomId == roomId
            && reservation.Id != excludedReservationId
            && (reservation.ReservationStatus == ReservationStatus.Upcoming
                || reservation.ReservationStatus == ReservationStatus.InHouse)
            && reservation.DateIn <= lastNight
            && (reservation.DateOut > firstNight
                || (reservation.DateIn == reservation.DateOut && reservation.DateOut == firstNight)),
            cancellationToken);
    }
}
