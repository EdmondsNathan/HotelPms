using System.Text.Json.Serialization;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Domain.Enums;

namespace HotelPms.Api.Configuration;

internal static class ApiJsonOptionsExtensions
{
    public static IServiceCollection ConfigureApiJsonOptions(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
        {
            var converters = options.SerializerOptions.Converters;
            converters.Add(new JsonStringEnumConverter<ReservationsView>());
            converters.Add(new JsonStringEnumConverter<ReservationsDateFilter>());
            converters.Add(new JsonStringEnumConverter<ReservationsOrderBy>());
            converters.Add(new JsonStringEnumConverter<ReservationStatus>());
            converters.Add(new JsonStringEnumConverter<HousekeepingStatus>());
            converters.Add(new JsonStringEnumConverter<MembershipTier>());
            // Todo: Employee role
        });
}
