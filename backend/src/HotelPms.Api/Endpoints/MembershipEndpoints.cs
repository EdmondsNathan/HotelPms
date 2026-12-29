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

        app.MapPost("/guests/{id}/membership", async Task<Results<
            Created<CreateMembershipResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            CreateMembershipCommand command,
            CreateMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, command, cancellationToken);
            return result switch
            {
                Guid membershipId => TypedResults.Created($"/memberships/{membershipId}", new CreateMembershipResponse(membershipId)),
                MembershipValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                MembershipNotFound missing => ApiProblems.NotFound("guest_not_found", missing.Message),
                MembershipConflict conflict => ApiProblems.Conflict("guest_already_has_membership", conflict.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        memberships.MapGet("{id}", async Task<Results<
            Ok<MembershipResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetMembershipQuery(id), cancellationToken);
            return result switch
            {
                MembershipResponse membership => TypedResults.Ok(membership),
                MembershipValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                MembershipNotFound missing => ApiProblems.NotFound("membership_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        memberships.MapPatch("{id}", async Task<Results<
            Ok<MembershipResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            UpdateMembershipChanges changes,
            UpdateMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                MembershipResponse membership => TypedResults.Ok(membership),
                MembershipValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                MembershipNotFound missing => ApiProblems.NotFound("membership_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/guests/{id}/membership", async Task<Results<
            Ok<MembershipResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetGuestMembershipHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetGuestMembershipQuery(id), cancellationToken);
            return result switch
            {
                MembershipResponse membership => TypedResults.Ok(membership),
                MembershipValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                MembershipNotFound missing => ApiProblems.NotFound("membership_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private sealed record CreateMembershipResponse(Guid Id);
}
