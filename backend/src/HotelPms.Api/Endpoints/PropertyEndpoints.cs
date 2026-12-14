using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.GetReservation;
using HotelPms.Application.Reservations.UpdateReservation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class PropertyEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/properties");

        reservations.MapGet("{id}", async Task<Result<
            Ok<PropertyResponse>,
            ValidationProblem,
            NotFound<PropertyErrorResponse>>> (
            Guid id,
            GetPropertyHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyQuery(id), cacellationToken);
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
    }
}
