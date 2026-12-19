using HotelPms.Application.RoomTypes;
using HotelPms.Application.RoomTypes.CreateRoomType;
using HotelPms.Application.RoomTypes.GetPropertyRoomTypes;
using HotelPms.Application.RoomTypes.GetRoomType;
using HotelPms.Application.RoomTypes.UpdateRoomType;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class RoomTypeEndpoints
{
    public static void MapRoomTypeEndpoints(this IEndpointRouteBuilder app)
    {
        var roomTypes = app.MapGroup("/room-types");

        app.MapPost("/properties/{id}/room-types", async Task<Results<
            Created<CreateRoomTypeResponse>,
            ValidationProblem,
            NotFound<RoomTypeErrorResponse>>> (
            Guid id,
            CreateRoomTypeCommand command,
            CreateRoomTypeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, command, cancellationToken);
            return result switch
            {
                Guid roomTypeId => TypedResults.Created($"/room-types/{roomTypeId}", new CreateRoomTypeResponse(roomTypeId)),
                RoomTypeValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => TypedResults.NotFound(new RoomTypeErrorResponse(missing.Message)),
                RoomTypeConflict => throw new InvalidOperationException("Creating a room type cannot return a conflict.")
            };
        });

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

        roomTypes.MapPatch("{id}", async Task<Results<
            Ok<RoomTypeResponse>,
            ValidationProblem,
            NotFound<RoomTypeErrorResponse>>> (
            Guid id,
            UpdateRoomTypeChanges changes,
            UpdateRoomTypeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                RoomTypeResponse roomType => TypedResults.Ok(roomType),
                RoomTypeValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => TypedResults.NotFound(new RoomTypeErrorResponse(missing.Message)),
                RoomTypeConflict => throw new InvalidOperationException("Updating a room type cannot return a conflict.")
            };
        });

        app.MapGet("/properties/{id}/room-types", async Task<Results<
            Ok<RoomTypeResponse[]>,
            ValidationProblem,
            NotFound<RoomTypeErrorResponse>>> (
            Guid id,
            GetPropertyRoomTypesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyRoomTypesQuery(id), cancellationToken);
            return result switch
            {
                RoomTypeResponse[] propertyRoomTypes => TypedResults.Ok(propertyRoomTypes),
                RoomTypeValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => TypedResults.NotFound(new RoomTypeErrorResponse(missing.Message)),
                RoomTypeConflict => throw new InvalidOperationException("Getting property room types cannot return a conflict.")
            };
        });
    }

    private sealed record CreateRoomTypeResponse(Guid Id);

    private sealed record RoomTypeErrorResponse(string Message);
}
