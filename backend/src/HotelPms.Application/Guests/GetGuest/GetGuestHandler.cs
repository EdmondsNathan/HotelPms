using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Guests.GetGuest;

public class GetGuestHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetGuestQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetGuestQuery> _validator = validator;

    public async Task<ResourceResult<GuestResponse, GuestValidationError, GuestNotFound>> HandleAsync(
        GetGuestQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new GuestValidationError(validation);
        }

        var guest = await _dbContext.Guests.FindAsync(
            [query.Id],
            cancellationToken);
        if (guest is null)
        {
            return new GuestNotFound(
                $"Guest {query.Id} was not found.");
        }

        return GuestResponse.FromGuest(guest);
    }
}
