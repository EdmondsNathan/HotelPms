using HotelPms.Domain.ValueObjects;

namespace HotelPms.Business.Reservations;

public readonly union ReservationDecision<T>(T, ReservationRejection)
    where T : notnull;

public enum ReservationRejection
{
    CheckoutBeforeCheckIn,
    ArrivalBeforeBusinessDate,
    DepartureBeforeBusinessDate,
    RoomTypeOutsideProperty,
    RoomIncompatible,
    AssignmentRequired,
    UnassignmentNotAllowed,
    NoAssignmentToCorrect,
    RoomTypeUnavailable,
    RoomUnavailable
}

public sealed record ApprovedReservationCreate(IReadOnlyList<Rate> Rates);

public sealed record ApprovedReservationUpdate(StayDates Stay, IReadOnlyList<Rate> Rates, bool Changed);
