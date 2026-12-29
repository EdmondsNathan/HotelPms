using FluentValidation;
using HotelPms.Domain.Entities;

namespace HotelPms.Application.RoomTypes;

internal static class RoomTypeDetailRules
{
    internal static IRuleBuilderOptions<T, string?> RoomTypeName<T>(
        this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().MaximumLength(RoomType.MaxNameLength);

    internal static IRuleBuilderOptions<T, string?> RoomTypeDescription<T>(
        this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().MaximumLength(RoomType.MaxDescriptionLength);

    internal static IRuleBuilderOptions<T, int?> RoomTypeOccupancy<T>(
        this IRuleBuilder<T, int?> rule) =>
        rule.GreaterThan(0);
}
