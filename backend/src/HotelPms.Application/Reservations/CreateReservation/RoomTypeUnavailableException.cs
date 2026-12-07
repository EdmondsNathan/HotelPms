namespace HotelPms.Application.Reservations.CreateReservation;

public class RoomTypeUnavailableException : Exception
{
    public RoomTypeUnavailableException()
        : base("The room type is unavailable for the requested dates")
    {
    }
}
