using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Memberships.GetGuestMembership;

public class GetGuestMembershipHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetGuestMembershipQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetGuestMembershipQuery> _validator = validator;

    public async Task<ResourceResult<MembershipResponse, MembershipValidationError, MembershipNotFound>> HandleAsync(
        GetGuestMembershipQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new MembershipValidationError(validation);
        }

        var membership = await _dbContext.Memberships.SingleOrDefaultAsync(
            m => m.GuestId == query.Id,
            cancellationToken);
        if (membership is null)
        {
            return new MembershipNotFound(
                $"Membership for guest {query.Id} was not found.");
        }

        return MembershipResponse.FromMembership(membership);
    }
}
