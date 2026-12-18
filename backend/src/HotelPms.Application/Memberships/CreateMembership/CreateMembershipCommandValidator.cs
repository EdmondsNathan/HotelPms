using FluentValidation;

namespace HotelPms.Application.Memberships.CreateMembership;

public class CreateMembershipCommandValidator
    : AbstractValidator<CreateMembershipCommand>
{
    public CreateMembershipCommandValidator()
    {
        RuleFor(x => x.MembershipTier).IsInEnum();
    }
}
