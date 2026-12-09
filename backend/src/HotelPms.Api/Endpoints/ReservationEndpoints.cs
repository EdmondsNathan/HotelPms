using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.GetReservation;
using HotelPms.Application.Reservations.UpdateReservation;
using Microsoft.AspNetCore.Http.HttpResults;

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
            Ok<ReservationResponse>,
            ValidationProblem,
            NotFound<ReservationErrorResponse>>> (
            Guid id,
            GetReservationHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetReservationQuery(id), cancellationToken);
            return result switch
            {
                ReservationResponse reservation => TypedResults.Ok(reservation),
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
    }

    private sealed record CreateReservationResponse(Guid Id);

    private sealed record ReservationErrorResponse(string Message);
}
