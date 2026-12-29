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
            ProblemHttpResult>> (
            Guid id,
            CreateRoomTypeCommand command,
            CreateRoomTypeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, command, cancellationToken);
            return result switch
            {
                Guid roomTypeId => TypedResults.Created($"/room-types/{roomTypeId}", new CreateRoomTypeResponse(roomTypeId)),
                RoomTypeValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => ApiProblems.NotFound("property_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        roomTypes.MapGet("{id}", async Task<Results<
            Ok<RoomTypeResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetRoomTypeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetRoomTypeQuery(id), cancellationToken);
            return result switch
            {
                RoomTypeResponse roomType => TypedResults.Ok(roomType),
                RoomTypeValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => ApiProblems.NotFound("room_type_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        roomTypes.MapPatch("{id}", async Task<Results<
            Ok<RoomTypeResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            UpdateRoomTypeChanges changes,
            UpdateRoomTypeHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, changes, cancellationToken);
            return result switch
            {
                RoomTypeResponse roomType => TypedResults.Ok(roomType),
                RoomTypeValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => ApiProblems.NotFound("room_type_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/properties/{id}/room-types", async Task<Results<
            Ok<RoomTypeResponse[]>,
            ValidationProblem,
            ProblemHttpResult>> (
            Guid id,
            GetPropertyRoomTypesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPropertyRoomTypesQuery(id), cancellationToken);
            return result switch
            {
                RoomTypeResponse[] propertyRoomTypes => TypedResults.Ok(propertyRoomTypes),
                RoomTypeValidationError validation => ApiProblems.Validation(validation.Errors.ToDictionary()),
                RoomTypeNotFound missing => ApiProblems.NotFound("property_not_found", missing.Message)
            };
        })
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private sealed record CreateRoomTypeResponse(Guid Id);
}
