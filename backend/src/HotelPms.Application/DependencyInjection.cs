using FluentValidation;
using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.GetReservation;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Reservations
        services.AddScoped<
            IValidator<CreateReservationCommand>,
            CreateReservationCommandValidator>();
        services.AddScoped<CreateReservationHandler>();

        services.AddScoped<
            IValidator<GetReservationQuery>,
            GetReservationQueryValidator>();
        services.AddScoped<GetReservationHandler>();

        services.AddScoped<RoomTypeAvailability>();

        return services;
    }
}
