using HotelPms.Application.Memberships;
using HotelPms.Application.Memberships.GetMembership;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class MembershipEndpoints
{
    public static void MapMembershipEndpoints(this IEndpointRouteBuilder app)
    {
        var memberships = app.MapGroup("/memberships");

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
                MembershipNotFound missing => TypedResults.NotFound(new MembershipErrorResponse(missing.Message))
            };
        });
    }

    private sealed record MembershipErrorResponse(string Message);
}
