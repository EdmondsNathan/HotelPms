using FluentValidation;

namespace HotelPms.Application.Memberships.GetMembership;

public class GetMembershipQueryValidator
    : AbstractValidator<GetMembershipQuery>
{
    public GetMembershipQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
