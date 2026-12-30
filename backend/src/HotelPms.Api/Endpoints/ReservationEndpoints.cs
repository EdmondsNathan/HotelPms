using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Application.Reservations.GetPropertyReservationByConfirmationCode;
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
            ProblemHttpResult>> (
            CreateReservationCommand command,
            CreateReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            return result switch
            {
                CreateReservationResponse created => TypedResults.Created($"/reservations/{created.Id}", created),
                ReservationValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                ReservationNotFound missing => ReservationNotFoundProblem(missing),
                ReservationConflict conflict => ReservationConflictProblem(conflict)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        reservations.MapGet("{id}", async Task<Results<
            Ok<ReservationDetailsResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetReservationQuery(id), cancellationToken);
            return result switch
            {
                ReservationDetailsResponse reservation => TypedResults.Ok(reservation),
                ReservationValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                ReservationNotFound missing => ReservationNotFoundProblem(missing)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        reservations.MapPatch("{id}", async Task<Results<
            Ok<ReservationResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            UpdateReservationChanges changes,
            UpdateReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                ReservationResponse reservation => TypedResults.Ok(reservation),
                ReservationValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                ReservationNotFound missing => ReservationNotFoundProblem(missing),
                ReservationConflict conflict => ReservationConflictProblem(conflict)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/properties/{id}/reservations/by-confirmation/{code}", async Task<Results<
            Ok<PropertyReservationListItem>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            string code,
            GetPropertyReservationByConfirmationCodeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetPropertyReservationByConfirmationCodeQuery(id, code), cancellationToken);
            return result switch
            {
                PropertyReservationListItem reservation => TypedResults.Ok(reservation),
                ReservationValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                ReservationNotFound missing => ReservationNotFoundProblem(missing)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/properties/{id}/reservations", async Task<Results<
            Ok<PropertyReservationsResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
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
                ReservationValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                ReservationNotFound missing => ReservationNotFoundProblem(missing)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static ProblemHttpResult ReservationNotFoundProblem(ReservationNotFound missing) =>
        ApiProblems.NotFound(missing.Reason switch
        {
            ReservationNotFoundReason.Reservation => "reservation_not_found",
            ReservationNotFoundReason.Guest => "guest_not_found",
            ReservationNotFoundReason.RoomType => "room_type_not_found",
            ReservationNotFoundReason.Property => "property_not_found",
            _ => throw new ArgumentOutOfRangeException(nameof(missing))
        }, missing.Message);

    private static ProblemHttpResult ReservationConflictProblem(ReservationConflict conflict) =>
        ApiProblems.Conflict(conflict.Reason switch
        {
            ReservationConflictReason.RoomTypeUnavailable => "room_type_unavailable",
            ReservationConflictReason.RoomUnavailable => "room_unavailable",
            ReservationConflictReason.CurrentRoomTypeUnavailable => "current_room_type_unavailable",
            _ => throw new ArgumentOutOfRangeException(nameof(conflict))
        }, conflict.Message);

    private sealed record SearchPropertyReservationsParameters(
        [FromQuery] DateOnly? StartDate = null,
        [FromQuery] DateOnly? EndDate = null,
        [FromQuery] ReservationsDateFilter? DateFilter = null,
        [FromQuery] ReservationsView? View = null,
        [FromQuery] string? GuestName = null,
        [FromQuery] Guid? MembershipId = null,
        [FromQuery] string? MembershipNumber = null,
        [FromQuery] ReservationStatus[]? Statuses = null,
        [FromQuery] ReservationsOrderBy OrderBy = ReservationsOrderBy.DateIn,
        [FromQuery] bool Descending = false,
        [FromQuery] int Page = 1,
        [FromQuery] int PageSize = 50,
        [FromQuery] string? SearchText = null);

    private static SearchPropertyReservationsQuery QueryFromParameters(
        Guid id,
        SearchPropertyReservationsParameters parameters) => new(
            id,
            parameters.StartDate,
            parameters.EndDate,
            parameters.DateFilter,
            parameters.View,
            GuestName: parameters.GuestName,
            MembershipId: parameters.MembershipId,
            MembershipNumber: parameters.MembershipNumber,
            Statuses: parameters.Statuses,
            OrderBy: parameters.OrderBy,
            Descending: parameters.Descending,
            Page: parameters.Page,
            PageSize: parameters.PageSize,
            SearchText: parameters.SearchText);
}
