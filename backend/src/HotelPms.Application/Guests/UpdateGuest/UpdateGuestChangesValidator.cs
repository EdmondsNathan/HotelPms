using FluentValidation;
using HotelPms.Application.Common.Inputs.ContactInfo;
using HotelPms.Application.Common.Inputs.Name;

namespace HotelPms.Application.Guests.UpdateGuest;

public class UpdateGuestChangesValidator
    : AbstractValidator<UpdateGuestChanges>
{
    public UpdateGuestChangesValidator()
    {
        RuleFor(x => x.Name!)
            .SetValidator(new NameInputValidator());

        RuleFor(x => x.ContactInfo!)
            .SetValidator(new ContactInfoInputValidator());
    }
}
