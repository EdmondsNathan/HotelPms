using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations.GetPropertyReservationByConfirmationCode;

public sealed class GetPropertyReservationByConfirmationCodeHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetPropertyReservationByConfirmationCodeQuery> validator)
{
    public async Task<ResourceResult<PropertyReservationListItem, ReservationValidationError, ReservationNotFound>> HandleAsync(
        GetPropertyReservationByConfirmationCodeQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        var code = query.Code.ToUpperInvariant();
        var reservation = await dbContext.Reservations
            .AsNoTracking()
            .Where(r => r.RoomType.PropertyId == query.Id && r.ConfirmationCode == code)
            .ProjectListItems()
            .SingleOrDefaultAsync(cancellationToken);

        if (reservation is null)
        {
            return new ReservationNotFound($"Reservation {code} was not found at property {query.Id}.");
        }

        return reservation;
    }
}
