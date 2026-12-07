using FluentValidation;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.GetReservation;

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
                try
                {
                    var id = await handler.HandleAsync(command, cancellationToken);
                    return Results.Created($"/reservations/{id}", new { id });
                }
                catch (ValidationException e)
                {
                    var errors = e.Errors
                        .GroupBy(error => error.PropertyName)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(error => error.ErrorMessage).ToArray());
                    return Results.ValidationProblem(errors);
                }
                catch (KeyNotFoundException e)
                {
                    return Results.NotFound(new { message = e.Message });
                }
                catch (ArgumentException e) when (e.ParamName == "roomType")
                {
                    return Results.BadRequest(new
                    {
                        message = "The room type must belong to the selected property."
                    });
                }
                catch (RoomTypeUnavailableException e)
                {
                    return Results.Conflict(new { message = e.Message });
                }
            });

        reservations.MapGet("{id}", async (
            Guid id,
            GetReservationHandler handler,
            CancellationToken cancellationToken) =>
            {
                try
                {
                    var query = new GetReservationQuery(id);
                    var reservationResponse = await handler.HandleAsync(query, cancellationToken);
                    return Results.Ok(reservationResponse);
                }
                catch (ValidationException e)
                {
                    var errors = e.Errors
                        .GroupBy(error => error.PropertyName)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(error => error.ErrorMessage).ToArray());
                    return Results.ValidationProblem(errors);
                }
                catch (KeyNotFoundException e)
                {
                    return Results.NotFound(new { message = e.Message });
                }
            });
    }
}
