using FluentValidation;

namespace HotelPms.Application.Properties.GetPropertyReservations;

public class GetPropertyReservationsQueryValidator
    : AbstractValidator<GetPropertyReservationsQuery>
{
    public GetPropertyReservationsQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Id cannot be empty");

        RuleFor(x => x)
            .Must(x => x.StartDate.HasValue == x.EndDate.HasValue)
            .WithMessage("Provide both StartDate and EndDate, or neither.");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("EndDate must be on or after StartDate.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be positive.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");
    }
}
