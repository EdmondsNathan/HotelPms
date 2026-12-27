using System.Text.Json.Serialization;
using HotelPms.Application.Reservations.SearchPropertyReservations;

namespace HotelPms.Api.Configuration;

internal static class ApiJsonOptionsExtensions
{
    public static IServiceCollection ConfigureApiJsonOptions(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
        {
            var converters = options.SerializerOptions.Converters;
            converters.Add(new JsonStringEnumConverter<ReservationsDateFilter>());
        });
}
