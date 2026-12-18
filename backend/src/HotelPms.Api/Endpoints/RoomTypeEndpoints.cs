using HotelPms.Application.RoomTypes;
using HotelPms.Application.RoomTypes.GetRoomType;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class RoomTypeEndpoints
{
    public static void MapRoomTypeEndpoints(this IEndpointRouteBuilder app)
    {
        var roomTypes = app.MapGroup("/room-types");

        roomTypes.MapGet("{id}", async Task<Results<
            Ok<RoomTypeResponse>,
            ValidationProblem,
            NotFound<RoomTypeErrorResponse>>> (
            Guid id,
            GetRoomTypeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRoomTypeQuery(id), cancellationToken);
            return result switch
            {
                RoomTypeResponse roomType => TypedResults.Ok(roomType),
                RoomTypeValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => TypedResults.NotFound(new RoomTypeErrorResponse(missing.Message)),
                RoomTypeConflict => throw new InvalidOperationException("Getting a room type cannot return a conflict.")
            };
        });

    private sealed record RoomTypeErrorResponse(string Message);
}
