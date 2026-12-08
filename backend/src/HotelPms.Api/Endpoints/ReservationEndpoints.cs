using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.GetReservation;
using HotelPms.Application.Reservations.UpdateReservation;

namespace HotelPms.Api.Endpoints;

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/reservations");

        reservations.MapPost("", async (
            CreateReservationCommand command,
            CreateReservationHandler handler,
            CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(command, cancellationToken);
                return ToHttpResult(result, id => Results.Created($"/reservations/{id}", new { id }));
            });

        reservations.MapGet("{id}", async (
            Guid id,
            GetReservationHandler handler,
            CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetReservationQuery(id), cancellationToken);
                return ToHttpResult(result, reservation => Results.Ok(reservation));
            });

        reservations.MapPatch("{id}", async (
            Guid id,
            UpdateReservationRequest request,
            UpdateReservationHandler handler,
            CancellationToken cancellationToken) =>
            {
                var command = new UpdateReservationCommand
                {
                    ReservationId = id,
                    DateIn = request.DateIn,
                    DateOut = request.DateOut,
                    RoomTypeId = request.RoomTypeId
                };
                var result = await handler.HandleAsync(command, cancellationToken);
                return ToHttpResult(result, reservation => Results.Ok(reservation));
            });
    }

    private sealed record UpdateReservationRequest(DateOnly? DateIn, DateOnly? DateOut, Guid? RoomTypeId);

    private static IResult ToHttpResult<T>(ReservationResult<T> result, Func<T, IResult> onSuccess)
        where T : notnull
    {
        return result switch
        {
            T value => onSuccess(value),
            ReservationValidationError validation => Results.ValidationProblem(
                validation.Errors.ToDictionary()),
            ReservationNotFound missing => Results.NotFound(new { message = missing.Message }),
            ReservationConflict conflict => Results.Conflict(new { message = conflict.Message })
        };
    }
}
