using HotelPms.Application.Guests;
using HotelPms.Application.Guests.GetGuest;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class GuestEndpoints
{
    public static void MapGuestEndpoints(this IEndpointRouteBuilder app)
    {
        var guests = app.MapGroup("/guests");

        guests.MapGet("{id}", async Task<Results<
            Ok<GuestResponse>,
            ValidationProblem,
            NotFound<GuestErrorResponse>>> (
            Guid id,
            GetGuestHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetGuestQuery(id), cancellationToken);
            return result switch
            {
                GuestResponse guest => TypedResults.Ok(guest),
                GuestValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                GuestNotFound missing => TypedResults.NotFound(new GuestErrorResponse(missing.Message)),
                GuestConflict => throw new InvalidOperationException("Getting a guest cannot return a conflict.")
            };
        });
    }
    private sealed record GuestErrorResponse(string Message);
}
