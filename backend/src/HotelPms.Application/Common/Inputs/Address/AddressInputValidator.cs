using FluentValidation;
using DomainAddress = HotelPms.Domain.ValueObjects.Address;

namespace HotelPms.Application.Common.Inputs.Address;

public class AddressInputValidator : AbstractValidator<AddressInput>
{
    public AddressInputValidator()
    {
        RuleFor(x => x.Line1)
            .NotEmpty()
            .MaximumLength(DomainAddress.MaxLength);

        RuleFor(x => x.Line2)
            .MaximumLength(DomainAddress.MaxLength);

        RuleFor(x => x.City)
            .NotEmpty()
            .MaximumLength(DomainAddress.MaxLength);

        RuleFor(x => x.Region)
            .MaximumLength(DomainAddress.MaxLength);

        RuleFor(x => x.PostalCode)
            .MaximumLength(DomainAddress.MaxPostalCodeLength);

        RuleFor(x => x.Country)
            .NotEmpty()
            .MaximumLength(DomainAddress.MaxLength);
    }
}
