using FluentValidation;
using HotelPms.Application.Common.Inputs.ContactInfo;
using HotelPms.Application.Common.Inputs.Name;

namespace HotelPms.Application.Guests.CreateGuest;

public class CreateGuestCommandValidator : AbstractValidator<CreateGuestCommand>
{
    public CreateGuestCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotNull()
            .SetValidator(new NameInputValidator());

        RuleFor(x => x.ContactInfo)
            .NotNull()
            .SetValidator(new ContactInfoInputValidator());
    }
}
