using FluentValidation;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

public class SearchPropertyReservationsQueryValidator
    : AbstractValidator<SearchPropertyReservationsQuery>
{
    public SearchPropertyReservationsQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Id cannot be empty");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("EndDate must be on or after StartDate.");

        RuleFor(x => x.DateFilter).IsInEnum();
        RuleFor(x => x.OrderBy).IsInEnum();
        RuleForEach(x => x.Statuses).IsInEnum();

        RuleFor(x => x.Page)
            .Cascade(CascadeMode.Stop)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be positive.")
            .Must((query, page) => (page - 1L) * query.PageSize <= int.MaxValue)
            .WithMessage("Page is too large for the requested page size.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");
    }
}
