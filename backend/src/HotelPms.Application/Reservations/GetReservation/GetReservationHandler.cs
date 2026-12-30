using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations.GetReservation;

public class GetReservationHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetReservationQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetReservationQuery> _validator = validator;

    public async Task<ResourceResult<ReservationDetailsResponse, ReservationValidationError, ReservationNotFound>> HandleAsync(
        GetReservationQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        var reservation = await _dbContext.Reservations.AsNoTracking()
            .Include(reservation => reservation.Guest)
            .Include(reservation => reservation.RoomType)
            .Include(reservation => reservation.Room)
            .SingleOrDefaultAsync(reservation => reservation.Id == query.Id, cancellationToken);
        if (reservation is null)
        {
            return new ReservationNotFound(
                $"Reservation {query.Id} was not found.");
        }

        var guest = reservation.Guest;
        return new ReservationDetailsResponse
        {
            Id = reservation.Id,
            ConfirmationCode = reservation.ConfirmationCode,
            DateIn = reservation.DateIn,
            DateOut = reservation.DateOut,
            ReservationStatus = reservation.ReservationStatus,
            Rates = reservation.Rates,
            GuestId = reservation.GuestId,
            RoomId = reservation.RoomId,
            RoomTypeId = reservation.RoomTypeId,
            Guest = new ReservationGuestSummary(
                $"{guest.Name.FirstName} {guest.Name.LastName}",
                guest.ContactInfo.PhoneNumber?.Value,
                guest.ContactInfo.EmailAddress?.Value),
            RoomTypeName = reservation.RoomType.Name,
            RoomNumber = reservation.Room?.RoomNumber
        };
    }
}
