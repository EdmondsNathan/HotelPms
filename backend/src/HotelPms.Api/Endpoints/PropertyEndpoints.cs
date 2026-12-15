using HotelPms.Application.Properties;
using HotelPms.Application.Properties.GetProperty;
using HotelPms.Application.Properties.GetPropertyReservations;
using HotelPms.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace HotelPms.Api.Endpoints;

public static class PropertyEndpoints
{
    public static void MapPropertyEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/properties");

        reservations.MapGet("{id}", async Task<Results<
            Ok<PropertyResponse>,
            ValidationProblem,
            NotFound<PropertyErrorResponse>>> (
            Guid id,
            GetPropertyHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyQuery(id), cancellationToken);
            return result switch
            {
                PropertyResponse property => TypedResults.Ok(property),
                PropertyValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                PropertyNotFound missing => TypedResults.NotFound(new PropertyErrorResponse(missing.Message)),
                PropertyConflict => throw new InvalidOperationException(
                    "Getting a property cannot return a conflict.")
            };
        });

        reservations.MapGet("{id}/reservations", async Task<Results<
            Ok<PropertyReservationsResponse>,
            ValidationProblem,
            NotFound<PropertyErrorResponse>>> (
            Guid id,
            [AsParameters] GetPropertyReservationsParameters parameters,
            GetPropertyReservationsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var query = QueryFromParameters(id, parameters);

            var result = await handler.HandleAsync(
                query,
                cancellationToken);
            return result switch
            {
                PropertyReservationsResponse property => TypedResults.Ok(property),
                PropertyValidationError validation => 
                    TypedResults.ValidationProblem(
                        validation.Errors.ToDictionary()),
                PropertyNotFound missing => TypedResults.NotFound(new PropertyErrorResponse(missing.Message)),
                PropertyConflict => throw new InvalidOperationException(
                    "Getting property reservations cannot return a conflict.")
            };
        });
    }

    private sealed record PropertyErrorResponse(string Message);

    private sealed record GetPropertyReservationsParameters(
        [FromQuery] DateOnly StartDate,
        [FromQuery] DateOnly EndDate,
        [FromQuery] string? GuestName = null,
        [FromQuery] Guid? MembershipId = null,
        [FromQuery] ReservationStatus[]? Statuses = null,
        [FromQuery] ReservationsOrderBy OrderBy = ReservationsOrderBy.DateIn,
        [FromQuery] bool Descending = false,
        [FromQuery] int Page = 1,
        [FromQuery] int PageSize = 50);

    private static GetPropertyReservationsQuery QueryFromParameters(
        Guid id,
        GetPropertyReservationsParameters parameters) => new(
            id,
            parameters.StartDate,
            parameters.EndDate,
            GuestName: parameters.GuestName,
            MembershipId: parameters.MembershipId,
            Statuses: parameters.Statuses,
            OrderBy: parameters.OrderBy,
            Descending: parameters.Descending,
            Page: parameters.Page,
            PageSize: parameters.PageSize);
}
