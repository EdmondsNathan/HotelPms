using FluentValidation;

namespace HotelPms.Application.Memberships.GetGuestMembership;

public class GetGuestMembershipQueryValidator
    : AbstractValidator<GetGuestMembershipQuery>
{
    public GetGuestMembershipQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
