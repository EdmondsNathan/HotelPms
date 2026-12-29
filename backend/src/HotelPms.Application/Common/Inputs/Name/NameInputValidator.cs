using FluentValidation;
using DomainName = HotelPms.Domain.ValueObjects.Name;

namespace HotelPms.Application.Common.Inputs.Name;

public class NameInputValidator : AbstractValidator<NameInput>
{
    public NameInputValidator()
    {
        RuleFor(x => x.FirstName == null ? null : x.FirstName.Trim())
            .NotEmpty()
            .MaximumLength(DomainName.MaxLength)
            .OverridePropertyName(nameof(NameInput.FirstName));

        RuleFor(x => x.LastName == null ? null : x.LastName.Trim())
            .NotEmpty()
            .MaximumLength(DomainName.MaxLength)
            .OverridePropertyName(nameof(NameInput.LastName));
    }
}
