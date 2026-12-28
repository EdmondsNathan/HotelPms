namespace HotelPms.Application.Reservations.GetReservation;

public sealed record ReservationDetailsResponse : ReservationResponse
{
    public required ReservationGuestSummary Guest { get; init; }
    public required string RoomTypeName { get; init; }
    public string? RoomNumber { get; init; }
}

public sealed record ReservationGuestSummary(string Name, string? Phone, string? Email);
