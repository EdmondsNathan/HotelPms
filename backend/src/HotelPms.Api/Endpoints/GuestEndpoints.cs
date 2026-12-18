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
                GuestValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                GuestNotFound => throw new InvalidOperationException("Creating a guest cannot return not found."),
                GuestConflict => throw new InvalidOperationException("Creating a guest cannot return a conflict.")
            };
        });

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

        guests.MapPatch("{id}", async Task<Results<
            Ok<GuestResponse>,
            ValidationProblem,
            NotFound<GuestErrorResponse>,
            Conflict<GuestErrorResponse>>> (
            Guid id,
            UpdateGuestChanges changes,
            UpdateGuestHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                GuestResponse guest => TypedResults.Ok(guest),
                GuestValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                GuestNotFound missing => TypedResults.NotFound(new GuestErrorResponse(missing.Message)),
                GuestConflict conflict => TypedResults.Conflict(new GuestErrorResponse(conflict.Message))
            };
        });
    }

    private sealed record CreateGuestResponse(Guid Id);

    private sealed record GuestErrorResponse(string Message);
}
