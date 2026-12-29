using HotelPms.Domain.Enums;

namespace HotelPms.Business.Reservations;

public interface IReservationInventory
{
    Task<RoomTypeInventory> GetRoomTypeInventoryAsync(
        Guid roomTypeId,
        DateOnly firstOccupiedDate,
        DateOnly lastOccupiedDate,
        IReadOnlyCollection<ReservationStatus> blockingStatuses,
        Guid? excludedReservationId,
        CancellationToken cancellationToken);

    Task<bool> HasRoomOverlapAsync(
        Guid roomId,
        DateOnly firstOccupiedDate,
        DateOnly lastOccupiedDate,
        IReadOnlyCollection<ReservationStatus> blockingStatuses,
        Guid excludedReservationId,
        CancellationToken cancellationToken);
}

public sealed record RoomTypeInventory(int RoomCount, int PeakBookedCount);
