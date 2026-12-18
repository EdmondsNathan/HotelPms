using HotelPms.Application.Memberships;
using HotelPms.Application.Memberships.CreateMembership;
using HotelPms.Application.Memberships.GetGuestMembership;
using HotelPms.Application.Memberships.GetMembership;
using HotelPms.Application.Memberships.UpdateMembership;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class MembershipEndpoints
{
    public static void MapMembershipEndpoints(this IEndpointRouteBuilder app)
    {
        var memberships = app.MapGroup("/memberships");

        app.MapPost("/guests/{id}/memberships", async Task<Results<
            Created<CreateMembershipResponse>,
            ValidationProblem,
            NotFound<MembershipErrorResponse>,
            Conflict<MembershipErrorResponse>>> (
            Guid id,
            CreateMembershipCommand command,
            CreateMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, command, cancellationToken);
            return result switch
            {
                Guid membershipId => TypedResults.Created($"/memberships/{membershipId}", new CreateMembershipResponse(membershipId)),
                MembershipValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                MembershipNotFound missing => TypedResults.NotFound(new MembershipErrorResponse(missing.Message)),
                MembershipConflict conflict => TypedResults.Conflict(new MembershipErrorResponse(conflict.Message))
            };
        });

        memberships.MapGet("{id}", async Task<Results<
            Ok<MembershipResponse>,
            ValidationProblem,
            NotFound<MembershipErrorResponse>>> (
            Guid id,
            GetMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetMembershipQuery(id), cancellationToken);
            return result switch
            {
                MembershipResponse membership => TypedResults.Ok(membership),
                MembershipValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                MembershipNotFound missing => TypedResults.NotFound(new MembershipErrorResponse(missing.Message)),
                MembershipConflict => throw new InvalidOperationException("Getting a membership cannot return a conflict.")
            };
        });

        memberships.MapPatch("{id}", async Task<Results<
            Ok<MembershipResponse>,
            ValidationProblem,
            NotFound<MembershipErrorResponse>>> (
            Guid id,
            UpdateMembershipChanges changes,
            UpdateMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                MembershipResponse membership => TypedResults.Ok(membership),
                MembershipValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                MembershipNotFound missing => TypedResults.NotFound(new MembershipErrorResponse(missing.Message)),
                MembershipConflict => throw new InvalidOperationException("Updating a membership cannot return a conflict.")
            };
        });

        app.MapGet("/guests/{id}/membership", async Task<Results<
            Ok<MembershipResponse>,
            ValidationProblem,
            NotFound<MembershipErrorResponse>>> (
            Guid id,
            GetGuestMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetGuestMembershipQuery(id), cancellationToken);
            return result switch
            {
                MembershipResponse membership => TypedResults.Ok(membership),
                MembershipValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                MembershipNotFound missing => TypedResults.NotFound(new MembershipErrorResponse(missing.Message)),
                MembershipConflict => throw new InvalidOperationException("Getting a guest membership cannot return a conflict.")
            };
        });
    }

    private sealed record CreateMembershipResponse(Guid Id);

    private sealed record MembershipErrorResponse(string Message);
}
