using System.Text.RegularExpressions;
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

        RuleFor(x => x.MembershipNumber)
            .Must(number => number is null || Regex.IsMatch(number.Trim(), @"\A[Mm][0-9]{6,19}\z"))
            .WithMessage("Membership number must be M followed by 6 to 19 digits.");

        RuleFor(x => x.View).IsInEnum();
        RuleFor(x => x.DateFilter).IsInEnum();
        RuleFor(x => x)
            .Must(HasValidDateFilters)
            .WithMessage("Supply a complete, ordered date range or a named view. Named views cannot be combined with date or status filters.");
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
        if (query.View is not null)
        {
            return query.StartDate is null && query.EndDate is null && query.DateFilter is null
                && query.Statuses is not { Count: > 0 };
        }

        return query.StartDate is { } start && query.EndDate is { } end && start <= end;
    }
}
