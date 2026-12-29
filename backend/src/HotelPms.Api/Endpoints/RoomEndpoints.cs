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
            ProblemHttpResult>> (
            Guid id,
            CreateRoomCommand command,
            CreateRoomHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, command, cancellationToken);
            return result switch
            {
                Guid roomId => TypedResults.Created($"/rooms/{roomId}", new CreateRoomResponse(roomId)),
                RoomValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomNotFound missing => ApiProblems.NotFound("room_type_not_found", missing.Message),
                RoomConflict conflict => ApiProblems.Conflict("room_number_already_exists", conflict.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        rooms.MapGet("{id}", async Task<Results<
            Ok<RoomResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetRoomHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRoomQuery(id), cancellationToken);
            return result switch
            {
                RoomResponse room => TypedResults.Ok(room),
                RoomValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomNotFound missing => ApiProblems.NotFound("room_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        rooms.MapPatch("{id}", async Task<Results<
            Ok<RoomResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            UpdateRoomChanges changes,
            UpdateRoomHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                RoomResponse room => TypedResults.Ok(room),
                RoomValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomNotFound missing => ApiProblems.NotFound("room_not_found", missing.Message),
                RoomConflict conflict => ApiProblems.Conflict("room_number_already_exists", conflict.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/room-types/{id}/rooms", async Task<Results<
            Ok<RoomResponse[]>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetRoomTypeRoomsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRoomTypeRoomsQuery(id), cancellationToken);
            return result switch
            {
                RoomResponse[] roomTypeRooms => TypedResults.Ok(roomTypeRooms),
                RoomValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomNotFound missing => ApiProblems.NotFound("room_type_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/properties/{id}/rooms", async Task<Results<
            Ok<RoomResponse[]>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetPropertyRoomsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyRoomsQuery(id), cancellationToken);
            return result switch
            {
                RoomResponse[] propertyRooms => TypedResults.Ok(propertyRooms),
                RoomValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomNotFound missing => ApiProblems.NotFound("property_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private sealed record CreateRoomResponse(Guid Id);
}
