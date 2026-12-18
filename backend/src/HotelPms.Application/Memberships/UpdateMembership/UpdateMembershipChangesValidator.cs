using FluentValidation;

namespace HotelPms.Application.Memberships.UpdateMembership;

public class UpdateMembershipChangesValidator
    : AbstractValidator<UpdateMembershipChanges>
{
    public UpdateMembershipChangesValidator()
    {
        RuleFor(x => x.MembershipTier).IsInEnum();
    }
}
