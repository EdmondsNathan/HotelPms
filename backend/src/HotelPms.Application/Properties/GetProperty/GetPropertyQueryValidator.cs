using FluentValidation;

namespace HotelPms.Application.Properties.GetProperty;

public class GetPropertyQueryValidator
    : AbstractValidator<GetPropertyQuery>
{
    public GetPropertyQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
