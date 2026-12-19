using HotelPms.Application.Rooms;
using HotelPms.Application.Rooms.CreateRoom;
using HotelPms.Application.Rooms.GetPropertyRooms;
using HotelPms.Application.Rooms.GetRoom;
using HotelPms.Application.Rooms.GetRoomTypeRooms;
using HotelPms.Application.Rooms.UpdateRoom;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

public static class RoomEndpoints
{
    public static void MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms");

        app.MapPost("/room-types/{id}/rooms", async Task<Results<
            Created<CreateRoomResponse>,
            ValidationProblem,
            NotFound<RoomErrorResponse>,
            Conflict<RoomErrorResponse>>> (
            Guid id,
            CreateRoomCommand command,
            CreateRoomHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, command, cancellationToken);
            return result switch
            {
                Guid roomId => TypedResults.Created($"/rooms/{roomId}", new CreateRoomResponse(roomId)),
                RoomValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomNotFound missing => TypedResults.NotFound(new RoomErrorResponse(missing.Message)),
                RoomConflict conflict => TypedResults.Conflict(new RoomErrorResponse(conflict.Message))
            };
        });

        rooms.MapGet("{id}", async Task<Results<
            Ok<RoomResponse>,
            ValidationProblem,
            NotFound<RoomErrorResponse>>> (
            Guid id,
            GetRoomHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRoomQuery(id), cancellationToken);
            return result switch
            {
                RoomResponse room => TypedResults.Ok(room),
                RoomValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomNotFound missing => TypedResults.NotFound(new RoomErrorResponse(missing.Message)),
                RoomConflict => throw new InvalidOperationException("Getting a room cannot return a conflict.")
            };
        });

        rooms.MapPatch("{id}", async Task<Results<
            Ok<RoomResponse>,
            ValidationProblem,
            NotFound<RoomErrorResponse>,
            Conflict<RoomErrorResponse>>> (
            Guid id,
            UpdateRoomChanges changes,
            UpdateRoomHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                RoomResponse room => TypedResults.Ok(room),
                RoomValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomNotFound missing => TypedResults.NotFound(new RoomErrorResponse(missing.Message)),
                RoomConflict conflict => TypedResults.Conflict(new RoomErrorResponse(conflict.Message))
            };
        });

        app.MapGet("/room-types/{id}/rooms", async Task<Results<
            Ok<RoomResponse[]>,
            ValidationProblem,
            NotFound<RoomErrorResponse>>> (
            Guid id,
            GetRoomTypeRoomsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRoomTypeRoomsQuery(id), cancellationToken);
            return result switch
            {
                RoomResponse[] roomTypeRooms => TypedResults.Ok(roomTypeRooms),
                RoomValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomNotFound missing => TypedResults.NotFound(new RoomErrorResponse(missing.Message)),
                RoomConflict => throw new InvalidOperationException("Getting room type rooms cannot return a conflict.")
            };
        });

        app.MapGet("/properties/{id}/rooms", async Task<Results<
            Ok<RoomResponse[]>,
            ValidationProblem,
            NotFound<RoomErrorResponse>>> (
            Guid id,
            GetPropertyRoomsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyRoomsQuery(id), cancellationToken);
            return result switch
            {
                RoomResponse[] propertyRooms => TypedResults.Ok(propertyRooms),
                RoomValidationError validation => TypedResults.ValidationProblem(
                    validation.Errors.ToDictionary()),
                RoomNotFound missing => TypedResults.NotFound(new RoomErrorResponse(missing.Message)),
                RoomConflict => throw new InvalidOperationException("Getting property rooms cannot return a conflict.")
            };
        });
    }

    private sealed record CreateRoomResponse(Guid Id);

    private sealed record RoomErrorResponse(string Message);
}
