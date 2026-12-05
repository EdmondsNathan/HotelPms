using FluentValidation;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Reservations.GetReservation;

public class GetReservationHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetReservationQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetReservationQuery> _validator = validator;

    public async Task<GetReservationResponse> HandleAsync(
        GetReservationQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(
            query,
            cancellationToken);

        var reservation = await _dbContext.Reservations.FindAsync(
            [query.Id],
            cancellationToken)
            ?? throw new KeyNotFoundException($"Reservation {query.Id} was not found.");

        return new GetReservationResponse
        {
            Id = reservation.Id,
            DateIn = reservation.DateIn,
            DateOut = reservation.DateOut,
            ReservationStatus = reservation.ReservationStatus,
            Rates = reservation.Rates,
            GuestId = reservation.GuestId,
            PropertyId = reservation.PropertyId,
            RoomId = reservation.RoomId,
            RoomTypeId = reservation.RoomTypeId
        };
    }
}
