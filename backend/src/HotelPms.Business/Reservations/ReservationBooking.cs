using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Business.Reservations;

public sealed class ReservationBooking(IReservationInventory inventory)
{
    private static readonly ReservationStatus[] InventoryBlockingStatuses =
        [ReservationStatus.Upcoming, ReservationStatus.InHouse];

    public async Task<ReservationDecision<ApprovedReservationCreate>> EvaluateCreateAsync(
        Guid roomTypeId,
        StayDates stay,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        if (stay.DateIn < businessDate)
        {
            return ReservationRejection.ArrivalBeforeBusinessDate;
        }

        if (!await HasCapacityAsync(roomTypeId, stay.FirstOccupiedDate, stay.LastOccupiedDate, null, cancellationToken))
        {
            return ReservationRejection.RoomTypeUnavailable;
        }

        return new ApprovedReservationCreate(ReservationPricing.Price(stay));
    }

    public async Task<ReservationDecision<ApprovedReservationUpdate>> EvaluateUpdateAsync(
        Reservation reservation,
        StayDates stay,
        RoomType roomType,
        Guid originalPropertyId,
        Guid? proposedRoomId,
        Room? room,
        bool unassignRequested,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        if (roomType.PropertyId != originalPropertyId)
        {
            return ReservationRejection.RoomTypeOutsideProperty;
        }

        var status = reservation.ReservationStatus;
        var upcoming = status == ReservationStatus.Upcoming;
        var inHouse = status == ReservationStatus.InHouse;
        var active = InventoryBlockingStatuses.Contains(status);
        var typeChanged = roomType.Id != reservation.RoomTypeId;
        var datesChanged = stay.DateIn != reservation.DateIn || stay.DateOut != reservation.DateOut;
        var roomChanged = proposedRoomId != reservation.RoomId;

        // Check Assignment
        if (proposedRoomId.HasValue &&
            (room is null || room.RoomTypeId != roomType.Id || room.PropertyId != roomType.PropertyId))
        {
            return ReservationRejection.RoomIncompatible;
        }

        if (unassignRequested && !upcoming)
        {
            return ReservationRejection.UnassignmentNotAllowed;
        }

        if (room is null && (inHouse || status == ReservationStatus.CheckedOut
            || (!active && reservation.RoomId.HasValue)))
        {
            return ReservationRejection.AssignmentRequired;
        }

        if (room is not null && reservation.RoomId is null &&
            status is ReservationStatus.Cancelled or ReservationStatus.NoShow)
        {
            return ReservationRejection.NoAssignmentToCorrect;
        }

        // Check Business Date and Inventory
        if (upcoming && stay.DateIn < businessDate)
        {
            return ReservationRejection.ArrivalBeforeBusinessDate;
        }

        if (inHouse && stay.DateOut < businessDate)
        {
            return ReservationRejection.DepartureBeforeBusinessDate;
        }

        var firstOccupiedDate = stay.FirstOccupiedDate < businessDate ? businessDate : stay.FirstOccupiedDate;
        var lastOccupiedDate = stay.LastOccupiedDate;
        if (active && firstOccupiedDate <= lastOccupiedDate)
        {
            if ((datesChanged || typeChanged) &&
                !await HasCapacityAsync(roomType.Id, firstOccupiedDate, lastOccupiedDate, reservation.Id, cancellationToken))
            {
                return ReservationRejection.RoomTypeUnavailable;
            }

            if (room is not null && (datesChanged || typeChanged || roomChanged) &&
                await inventory.HasRoomOverlapAsync(
                    room.Id, firstOccupiedDate, lastOccupiedDate, InventoryBlockingStatuses, reservation.Id, cancellationToken))
            {
                return ReservationRejection.RoomUnavailable;
            }
        }

        // Price Approved Stay
        var rates = datesChanged || typeChanged
            ? ReservationPricing.Price(stay, typeChanged ? null : reservation.Rates)
            : reservation.Rates.ToArray();

        return new ApprovedReservationUpdate(stay, rates, datesChanged || typeChanged || roomChanged);
    }

    private async Task<bool> HasCapacityAsync(
        Guid roomTypeId,
        DateOnly firstOccupiedDate,
        DateOnly lastOccupiedDate,
        Guid? excludedReservationId,
        CancellationToken cancellationToken)
    {
        var facts = await inventory.GetRoomTypeInventoryAsync(
            roomTypeId, firstOccupiedDate, lastOccupiedDate, InventoryBlockingStatuses, excludedReservationId, cancellationToken);
        return facts.PeakBookedCount < facts.RoomCount;
    }
}
