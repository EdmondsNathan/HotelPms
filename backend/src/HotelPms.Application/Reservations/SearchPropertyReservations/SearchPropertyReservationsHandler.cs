using System.Linq.Expressions;
using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Reservations.SearchPropertyReservations;

public class SearchPropertyReservationsHandler(
    HotelPmsDbContext dbContext,
    IValidator<SearchPropertyReservationsQuery> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<SearchPropertyReservationsQuery> _validator = validator;

    public async Task<ResourceResult<PropertyReservationsResponse, ReservationValidationError, ReservationNotFound>> HandleAsync(
        SearchPropertyReservationsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Validate Search Query
        var validation = await _validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return new ReservationValidationError(validation);
        }

        // Scope Query to Property
        var reservations = _dbContext.Reservations
            .AsNoTracking()
            .Where(r => r.RoomType.PropertyId == query.Id);

        // Apply Filters
        reservations = ApplyFilters(reservations, query);

        // Apply Sorting
        reservations = ApplySorting(reservations, query);

        // Select Page Window
        var offset = (query.Page - 1) * query.PageSize;
        reservations = reservations
            .Skip(offset)
            .Take(query.PageSize + 1);

        // Fetch Page and Detect Next Page
        var items = await reservations
            .Select(r => new PropertyReservationListItem(
                r.Id,
                r.DateIn,
                r.DateOut,
                r.ReservationStatus,
                r.Rates,
                r.GuestId,
                r.RoomId,
                r.RoomTypeId,
                r.Guest.Name.FirstName + " " + r.Guest.Name.LastName,
                r.Room == null ? null : r.Room.RoomNumber))
            .ToListAsync(cancellationToken);

        var hasNextPage = items.Count > query.PageSize;
        if (hasNextPage)
        {
            items.RemoveAt(query.PageSize);
        }

        // Check Property When Results Are Empty
        if (items.Count == 0
            && !await _dbContext.Properties.AnyAsync(
                p => p.Id == query.Id,
                cancellationToken))
        {
            return new ReservationNotFound($"Property {query.Id} was not found.", ReservationNotFoundReason.Property);
        }

        return new PropertyReservationsResponse(
            items,
            query.Page,
            query.PageSize,
            hasNextPage);
    }

    private static IQueryable<Reservation> ApplyFilters(IQueryable<Reservation> reservations, SearchPropertyReservationsQuery query)
    {
        if (query.View is { } view)
        {
            reservations = view switch
            {
                ReservationsView.InHouse => reservations.Where(r => r.ReservationStatus == ReservationStatus.InHouse),
                ReservationsView.Upcoming => reservations.Where(r =>
                    r.ReservationStatus == ReservationStatus.Upcoming && r.DateIn > r.RoomType.Property.BusinessDate),
                ReservationsView.Today => reservations.Where(r =>
                    r.ReservationStatus == ReservationStatus.InHouse
                    || (r.ReservationStatus == ReservationStatus.Upcoming && r.DateIn == r.RoomType.Property.BusinessDate)),
                _ => throw new ArgumentOutOfRangeException(nameof(query.View)),
            };
        }
        else if (query.StartDate is { } start && query.EndDate is { } end)
        {
            reservations = query.DateFilter switch
            {
                null or ReservationsDateFilter.StayOverlap => reservations.Where(r => r.DateIn <= end && r.DateOut >= start),
                ReservationsDateFilter.DateIn => reservations.Where(r => r.DateIn >= start && r.DateIn <= end),
                ReservationsDateFilter.DateOut => reservations.Where(r => r.DateOut >= start && r.DateOut <= end),
                _ => throw new ArgumentOutOfRangeException(nameof(query.DateFilter)),
            };
        }

        // Apply Optional Filters
        if (query.SearchText?.Trim() is { Length: > 0 } searchText)
        {
            var escapedText = searchText.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var namePattern = $"%{escapedText}%";
            reservations = reservations.Where(r =>
                EF.Functions.ILike(r.Guest.Name.FirstName + " " + r.Guest.Name.LastName, namePattern, "!")
                || (r.Room != null && r.Room.RoomNumber == searchText));
        }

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
        SearchPropertyReservationsQuery query)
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
