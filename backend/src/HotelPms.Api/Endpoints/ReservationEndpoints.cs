using FluentValidation;
using HotelPms.Application.Reservations.CreateReservation;

namespace HotelPms.Api.Endpoints;

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/reservations");

        reservations.MapPost("", async(
            CreateReservationCommand command,
            CreateReservationHandler handler,
            CancellationToken cancellationToken) =>
            {
                try
                {
                    var id = await handler.HandleAsync(command, cancellationToken);
                    return Results.Json(new { id }, statusCode: StatusCodes.Status201Created);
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
            });
    }
}
