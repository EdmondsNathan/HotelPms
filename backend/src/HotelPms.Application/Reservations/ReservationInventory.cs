using HotelPms.Business.Reservations;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations;

public sealed class ReservationInventory(HotelPmsDbContext dbContext) : IReservationInventory
{
    public Task<RoomTypeInventory> GetRoomTypeInventoryAsync(
        Guid roomTypeId,
        DateOnly firstOccupiedDate,
        DateOnly lastOccupiedDate,
        IReadOnlyCollection<ReservationStatus> blockingStatuses,
        Guid? excludedReservationId,
        CancellationToken cancellationToken)
    {
        var statuses = blockingStatuses.Select(status => (int)status).ToArray();

        return dbContext.Database.SqlQuery<RoomTypeInventory>($"""
            SELECT
                (SELECT count(*)::int
                 FROM "Rooms" AS room
                 WHERE room."RoomTypeId" = {roomTypeId}) AS "RoomCount",
                COALESCE(MAX(booked_per_date), 0)::int AS "PeakBookedCount"
            FROM (
                SELECT count(*) AS booked_per_date
                FROM generate_series(0, {lastOccupiedDate}::date - {firstOccupiedDate}::date) AS days(offset_days)
                JOIN "Reservations" AS reservation
                   ON reservation."RoomTypeId" = {roomTypeId}
                  AND reservation."Id" IS DISTINCT FROM {excludedReservationId}::uuid
                  AND reservation."ReservationStatus" = ANY ({statuses})
                  AND reservation."DateIn" <= {lastOccupiedDate}::date
                  AND (reservation."DateOut" > {firstOccupiedDate}::date
                       OR (reservation."DateIn" = reservation."DateOut"
                           AND reservation."DateIn" = {firstOccupiedDate}::date))
                  AND reservation."DateIn" <= {firstOccupiedDate}::date + days.offset_days
                  AND (reservation."DateOut" > {firstOccupiedDate}::date + days.offset_days
                       OR (reservation."DateIn" = reservation."DateOut"
                           AND reservation."DateIn" = {firstOccupiedDate}::date + days.offset_days))
                GROUP BY days.offset_days
            ) AS booked
            """).SingleAsync(cancellationToken);
    }

    public Task<bool> HasRoomOverlapAsync(
        Guid roomId,
        DateOnly firstOccupiedDate,
        DateOnly lastOccupiedDate,
        IReadOnlyCollection<ReservationStatus> blockingStatuses,
        Guid excludedReservationId,
        CancellationToken cancellationToken) =>
        dbContext.Reservations.AnyAsync(reservation =>
            reservation.RoomId == roomId
            && reservation.Id != excludedReservationId
            && blockingStatuses.Contains(reservation.ReservationStatus)
            && reservation.DateIn <= lastOccupiedDate
            && (reservation.DateOut > firstOccupiedDate
                || (reservation.DateIn == reservation.DateOut && reservation.DateOut == firstOccupiedDate)),
            cancellationToken);
}
