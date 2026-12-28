using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Application.Reservations.GetReservation;
using HotelPms.Application.Reservations.UpdateReservation;
using HotelPms.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace HotelPms.Api.Endpoints;

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/reservations");

        reservations.MapPost("", async Task<Results<
            Created<CreateReservationResponse>,
            ValidationProblem,
            NotFound<ReservationErrorResponse>,
            Conflict<ReservationErrorResponse>>> (
            CreateReservationCommand command,
            CreateReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            return result switch
            {
                Guid id => TypedResults.Created($"/reservations/{id}", new CreateReservationResponse(id)),
                ReservationValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                ReservationNotFound missing => TypedResults.NotFound(new ReservationErrorResponse(missing.Message)),
                ReservationConflict conflict => TypedResults.Conflict(new ReservationErrorResponse(conflict.Message))
            };
        });

        reservations.MapGet("{id}", async Task<Results<
            Ok<ReservationDetailsResponse>,
            ValidationProblem,
            NotFound<ReservationErrorResponse>>> (
            Guid id,
            GetReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetReservationQuery(id), cancellationToken);
            return result switch
            {
                ReservationDetailsResponse reservation => TypedResults.Ok(reservation),
                ReservationValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                ReservationNotFound missing => TypedResults.NotFound(new ReservationErrorResponse(missing.Message)),
                ReservationConflict => throw new InvalidOperationException("Getting a reservation cannot return a conflict.")
            };
        });

        reservations.MapPatch("{id}", async Task<Results<
            Ok<ReservationResponse>,
            ValidationProblem,
            NotFound<ReservationErrorResponse>,
            Conflict<ReservationErrorResponse>>> (
            Guid id,
            UpdateReservationChanges changes,
            UpdateReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                ReservationResponse reservation => TypedResults.Ok(reservation),
                ReservationValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                ReservationNotFound missing => TypedResults.NotFound(new ReservationErrorResponse(missing.Message)),
                ReservationConflict conflict => TypedResults.Conflict(new ReservationErrorResponse(conflict.Message))
            };
        });

        app.MapGet("/properties/{id}/reservations", async Task<Results<
            Ok<PropertyReservationsResponse>,
            ValidationProblem,
            NotFound<ReservationErrorResponse>>> (
            Guid id,
            [AsParameters] SearchPropertyReservationsParameters parameters,
            SearchPropertyReservationsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var query = QueryFromParameters(id, parameters);

            var result = await handler.HandleAsync(
                query,
                cancellationToken);
            return result switch
            {
                PropertyReservationsResponse propertyReservations => TypedResults.Ok(propertyReservations),
                ReservationValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                ReservationNotFound missing => TypedResults.NotFound(new ReservationErrorResponse(missing.Message)),
                ReservationConflict => throw new InvalidOperationException(
                    "Getting property reservations cannot return a conflict.")
            };
        });
    }

    private sealed record CreateReservationResponse(Guid Id);

    private sealed record ReservationErrorResponse(string Message);

    private sealed record SearchPropertyReservationsParameters(
        [FromQuery] DateOnly StartDate,
        [FromQuery] DateOnly EndDate,
        [FromQuery] string? GuestName = null,
        [FromQuery] Guid? MembershipId = null,
        [FromQuery] ReservationStatus[]? Statuses = null,
        [FromQuery] ReservationsOrderBy OrderBy = ReservationsOrderBy.DateIn,
        [FromQuery] bool Descending = false,
        [FromQuery] int Page = 1,
        [FromQuery] int PageSize = 50,
        [FromQuery] ReservationsDateFilter DateFilter = ReservationsDateFilter.StayOverlap,
        [FromQuery] string? SearchText = null);

    private static SearchPropertyReservationsQuery QueryFromParameters(
        Guid id,
        SearchPropertyReservationsParameters parameters) => new(
            id,
            parameters.StartDate,
            parameters.EndDate,
            GuestName: parameters.GuestName,
            MembershipId: parameters.MembershipId,
            Statuses: parameters.Statuses,
            OrderBy: parameters.OrderBy,
            Descending: parameters.Descending,
            Page: parameters.Page,
            PageSize: parameters.PageSize,
            DateFilter: parameters.DateFilter,
            SearchText: parameters.SearchText);
}
