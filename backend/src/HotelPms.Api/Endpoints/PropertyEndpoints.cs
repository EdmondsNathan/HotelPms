using HotelPms.Application.Properties;
using HotelPms.Application.Properties.GetProperty;
using Microsoft.AspNetCore.Http.HttpResults;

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
    }

    private sealed record PropertyErrorResponse(string Message);
}
