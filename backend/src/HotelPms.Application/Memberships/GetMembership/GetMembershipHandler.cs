using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Memberships.GetMembership;

public class GetMembershipHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetMembershipQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetMembershipQuery> _validator = validator;

    public async Task<ResourceResult<MembershipResponse, MembershipValidationError, MembershipNotFound>> HandleAsync(
        GetMembershipQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new MembershipValidationError(validation);
        }

        var membership = await _dbContext.Memberships.FindAsync(
            [query.Id],
            cancellationToken);
        if (membership is null)
        {
            return new MembershipNotFound(
                $"Membership {query.Id} was not found.");
        }

        return MembershipResponse.FromMembership(membership);
    }
}
