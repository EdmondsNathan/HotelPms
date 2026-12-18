using FluentValidation;
using DomainName = HotelPms.Domain.ValueObjects.Name;

namespace HotelPms.Application.Common.Inputs.Name;

public class NameInputValidator : AbstractValidator<NameInput>
{
    public NameInputValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(DomainName.MaxLength);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(DomainName.MaxLength);
    }
}
