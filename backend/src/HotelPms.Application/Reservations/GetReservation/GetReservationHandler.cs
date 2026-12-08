using FluentValidation;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Reservations.GetReservation;

public class GetReservationHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetReservationQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetReservationQuery> _validator = validator;

    public async Task<ReservationResult<GetReservationResponse>> HandleAsync(
        GetReservationQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        var reservation = await _dbContext.Reservations.FindAsync(
            [query.Id],
            cancellationToken);
        if (reservation is null)
        {
            return new ReservationNotFound(
                $"Reservation {query.Id} was not found.");
        }

        var response = new GetReservationResponse
        {
            Id = reservation.Id,
            DateIn = reservation.DateIn,
            DateOut = reservation.DateOut,
            ReservationStatus = reservation.ReservationStatus,
            Rates = reservation.Rates,
            GuestId = reservation.GuestId,
            RoomId = reservation.RoomId,
            RoomTypeId = reservation.RoomTypeId
        };

        return response;
    }
}
