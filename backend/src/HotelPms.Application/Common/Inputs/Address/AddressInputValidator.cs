using FluentValidation;
using DomainAddress = HotelPms.Domain.ValueObjects.Address;

namespace HotelPms.Application.Common.Inputs.Address;

public class AddressInputValidator : AbstractValidator<AddressInput>
{
    public AddressInputValidator()
    {
        RuleFor(x => x.Line1 == null ? null : x.Line1.Trim())
            .NotEmpty()
            .MaximumLength(DomainAddress.MaxLength)
            .OverridePropertyName(nameof(AddressInput.Line1));

        RuleFor(x => x.Line2 == null ? null : x.Line2.Trim())
            .MaximumLength(DomainAddress.MaxLength)
            .OverridePropertyName(nameof(AddressInput.Line2));

        RuleFor(x => x.City == null ? null : x.City.Trim())
            .NotEmpty()
            .MaximumLength(DomainAddress.MaxLength)
            .OverridePropertyName(nameof(AddressInput.City));

        RuleFor(x => x.Region == null ? null : x.Region.Trim())
            .MaximumLength(DomainAddress.MaxLength)
            .OverridePropertyName(nameof(AddressInput.Region));

        RuleFor(x => x.PostalCode == null ? null : x.PostalCode.Trim())
            .MaximumLength(DomainAddress.MaxPostalCodeLength)
            .OverridePropertyName(nameof(AddressInput.PostalCode));

        RuleFor(x => x.Country == null ? null : x.Country.Trim())
            .NotEmpty()
            .MaximumLength(DomainAddress.MaxLength)
            .OverridePropertyName(nameof(AddressInput.Country));
    }
}
