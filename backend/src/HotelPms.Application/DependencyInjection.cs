using FluentValidation;
using HotelPms.Application.Reservations.CreateReservation;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPms.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<
            IValidator<CreateReservationCommand>,
            CreateReservationCommandValidator>();
        services.AddScoped<CreateReservationHandler>();

        return services;
    }
}
