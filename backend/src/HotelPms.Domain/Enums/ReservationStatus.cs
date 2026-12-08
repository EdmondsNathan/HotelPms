namespace HotelPms.Domain.Enums;

[Flags]
public enum ReservationStatus
{
    Upcoming = 1 << 0,
    InHouse = 1 << 1,
    CheckedOut = 1 << 2,
    Cancelled = 1 << 3,
    NoShow = 1 << 4,
}
