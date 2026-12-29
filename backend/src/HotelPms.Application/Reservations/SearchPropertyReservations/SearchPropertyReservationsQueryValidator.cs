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

        RuleFor(x => x.View).IsInEnum();
        RuleFor(x => x)
            .Must(HasValidDateFilters)
            .WithMessage("Supply at least one complete, ordered arrival or departure range; named views cannot be combined with date or status filters.");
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

    private static bool HasValidDateFilters(SearchPropertyReservationsQuery query)
    {
        var hasArrival = query.ArrivalFrom is not null || query.ArrivalThrough is not null;
        var hasDeparture = query.DepartureFrom is not null || query.DepartureThrough is not null;
        var arrivalComplete = query.ArrivalFrom is not null && query.ArrivalThrough is not null;
        var departureComplete = query.DepartureFrom is not null && query.DepartureThrough is not null;
        var rangesValid = (!hasArrival || arrivalComplete && query.ArrivalFrom <= query.ArrivalThrough)
            && (!hasDeparture || departureComplete && query.DepartureFrom <= query.DepartureThrough);

        if (query.View is not null)
        {
            return !hasArrival && !hasDeparture && query.Statuses is not { Count: > 0 };
        }

        return rangesValid && (arrivalComplete || departureComplete);
    }
}
