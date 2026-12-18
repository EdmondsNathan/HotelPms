using FluentValidation;
using HotelPms.Application.Common.Inputs.Address;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Common.Inputs.ContactInfo;

public class ContactInfoInputValidator : AbstractValidator<ContactInfoInput>
{
    public ContactInfoInputValidator()
    {
        RuleFor(x => x)
            .Must(x => x.Address is not null ||
                !string.IsNullOrWhiteSpace(x.PhoneNumber) ||
                !string.IsNullOrWhiteSpace(x.EmailAddress))
            .WithMessage("At least one contact method is required.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .MaximumLength(PhoneNumber.MaxLength)
            .When(x => x.PhoneNumber is not null);

        RuleFor(x => x.EmailAddress)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(EmailAddress.MaxLength)
            .EmailAddress()
            .When(x => x.EmailAddress is not null);

        RuleFor(x => x.Address!)
            .SetValidator(new AddressInputValidator());
    }
}
