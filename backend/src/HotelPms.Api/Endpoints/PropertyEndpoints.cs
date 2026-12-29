using HotelPms.Application.Properties;
using HotelPms.Application.Properties.GetProperty;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class PropertyEndpoints
{
    public static void MapPropertyEndpoints(this IEndpointRouteBuilder app)
    {
        var properties = app.MapGroup("/properties");

        properties.MapGet("{id}", async Task<Results<
            Ok<PropertyResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetPropertyHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyQuery(id), cancellationToken);
            return result switch
            {
                PropertyResponse property => TypedResults.Ok(property),
                PropertyValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                PropertyNotFound missing => ApiProblems.NotFound("property_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
