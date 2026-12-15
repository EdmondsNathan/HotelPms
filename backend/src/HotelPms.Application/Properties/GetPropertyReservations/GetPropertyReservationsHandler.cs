using System.Linq.Expressions;
using FluentValidation;
using HotelPms.Application.Reservations;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Properties.GetPropertyReservations;

public class GetPropertyReservationsHandler(
    HotelPmsDbContext dbContext,
    IValidator<GetPropertyReservationsQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<GetPropertyReservationsQuery> _validator = validator;

    public async Task<PropertyResult<PropertyReservationsResponse>> HandleAsync(
        GetPropertyReservationsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validation
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new PropertyValidationError(validation);
        }

        // Create Queryable
        var reservations = _dbContext.Reservations
            .AsNoTracking()
            .Where(r => r.RoomType.PropertyId == query.Id);

        // Filtering
        reservations = ApplyFilters(reservations, query);

        // Sorting
        reservations = ApplySorting(reservations, query);

        // Pagination
        var offset = (query.Page - 1) * query.PageSize;
        reservations = reservations
            .Skip(offset)
            .Take(query.PageSize + 1);

        // Perform Query
        var items = await reservations
            .Select(r => ReservationResponse.FromReservation(r))
            .ToListAsync(cancellationToken);

        var hasNextPage = items.Count > query.PageSize;
        if (hasNextPage)
        {
            items.RemoveAt(query.PageSize);
        }

        // Does Property Exist? (Only awaits if we got 0 results)
        if (items.Count == 0
            && !await _dbContext.Properties.AnyAsync(
                p => p.Id == query.Id,
                cancellationToken))
        {
            return new PropertyNotFound($"Property {query.Id} was not found.");
        }

        return new PropertyReservationsResponse(
            items,
            query.Page,
            query.PageSize,
            hasNextPage);
    }

    private static IQueryable<Reservation> ApplyFilters(IQueryable<Reservation> reservations, GetPropertyReservationsQuery query)
    {
        // Required Filters
        reservations = reservations.Where(r =>
            r.DateIn <= query.EndDate && r.DateOut >= query.StartDate);

        // Optional Filters
        if (query.GuestName is { } guestName)
        {
            reservations = reservations.Where(r =>
                r.Guest.Name.FirstName.Contains(guestName)
                || r.Guest.Name.LastName.Contains(guestName));
        }

        if (query.MembershipId is { } membershipId)
        {
            reservations = reservations.Where(r =>
                r.Guest.Membership != null
                && r.Guest.Membership.Id == membershipId);
        }

        if (query.Statuses is { Count: > 0 } statuses)
        {
            reservations = reservations.Where(r =>
                statuses.Contains(r.ReservationStatus));
        }

        return reservations;
    }

    private static IOrderedQueryable<Reservation> ApplySorting(
        IQueryable<Reservation> reservations,
        GetPropertyReservationsQuery query)
    {
        return (query.OrderBy switch
        {
            ReservationsOrderBy.DateIn => OrderBy(r => r.DateIn),
            ReservationsOrderBy.DateOut => OrderBy(r => r.DateOut),
            ReservationsOrderBy.Status => OrderBy(r => r.ReservationStatus),
            ReservationsOrderBy.GuestName => query.Descending
                ? reservations.OrderByDescending(r => r.Guest.Name.LastName)
                    .ThenByDescending(r => r.Guest.Name.FirstName)
                : reservations.OrderBy(r => r.Guest.Name.LastName)
                    .ThenBy(r => r.Guest.Name.FirstName),
            ReservationsOrderBy.RoomType => OrderBy(r => r.RoomType.Name),
            _ => throw new ArgumentOutOfRangeException(
                nameof(query),
                query.OrderBy,
                "Unsupported reservation sort.")
        })
            .ThenBy(r => r.Id);

        IOrderedQueryable<Reservation> OrderBy<TKey>(Expression<Func<Reservation, TKey>> keySelector) =>
            query.Descending
                ? reservations.OrderByDescending(keySelector)
                : reservations.OrderBy(keySelector);
    }
}
