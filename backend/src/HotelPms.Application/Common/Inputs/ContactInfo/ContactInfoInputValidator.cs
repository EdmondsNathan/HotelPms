using FluentValidation;
using HotelPms.Application.Common.Inputs.Address;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Common.Inputs.ContactInfo;

public class ContactInfoInputValidator : AbstractValidator<ContactInfoInput>
{
    public ContactInfoInputValidator()
    {
        RuleFor(x => x.PhoneNumber == null ? null : x.PhoneNumber.Trim())
            .NotEmpty()
            .MaximumLength(PhoneNumber.MaxLength)
            .OverridePropertyName(nameof(ContactInfoInput.PhoneNumber))
            .When(x => x.PhoneNumber is not null);

        RuleFor(x => x.EmailAddress == null ? null : x.EmailAddress.Trim())
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(EmailAddress.MaxLength)
            .EmailAddress()
            .OverridePropertyName(nameof(ContactInfoInput.EmailAddress))
            .When(x => x.EmailAddress is not null);

        RuleFor(x => x.Address!)
            .SetValidator(new AddressInputValidator());
    }
}
