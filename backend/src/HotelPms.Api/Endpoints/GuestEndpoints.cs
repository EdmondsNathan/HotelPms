using HotelPms.Application.Guests;
using HotelPms.Application.Guests.CreateGuest;
using HotelPms.Application.Guests.GetGuest;
using HotelPms.Application.Guests.UpdateGuest;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class GuestEndpoints
{
    public static void MapGuestEndpoints(this IEndpointRouteBuilder app)
    {
        var guests = app.MapGroup("/guests");

        guests.MapPost("", async Task<Results<
            Created<CreateGuestResponse>,
            ValidationProblem>> (
            CreateGuestCommand command,
            CreateGuestHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            return result switch
            {
                Guid id => TypedResults.Created($"/guests/{id}", new CreateGuestResponse(id)),
                GuestValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary())
            };
        });

        guests.MapGet("{id}", async Task<Results<
            Ok<GuestResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetGuestHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetGuestQuery(id), cancellationToken);
            return result switch
            {
                GuestResponse guest => TypedResults.Ok(guest),
                GuestValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                GuestNotFound missing => ApiProblems.NotFound("guest_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        guests.MapPatch("{id}", async Task<Results<
            Ok<GuestResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            UpdateGuestChanges changes,
            UpdateGuestHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                GuestResponse guest => TypedResults.Ok(guest),
                GuestValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                GuestNotFound missing => ApiProblems.NotFound("guest_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private sealed record CreateGuestResponse(Guid Id);
}
