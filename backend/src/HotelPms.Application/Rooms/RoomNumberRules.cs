using FluentValidation;
using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HotelPms.Application.Rooms;

internal static class RoomNumberRules
{
    internal static IRuleBuilderOptions<T, string?> ValidRoomNumber<T>(
        this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty()
            .Must(number => number is null || Room.NormalizeRoomNumber(number).Length <= Room.MaxRoomNumberLength)
            .WithMessage($"Room Number must be at most {Room.MaxRoomNumberLength} characters.");

    internal static bool IsDuplicate(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Rooms_PropertyId_RoomNumber"
        };

    internal static RoomConflict Duplicate(string roomNumber) =>
        new($"Room number {roomNumber} already exists at this property.");
}
