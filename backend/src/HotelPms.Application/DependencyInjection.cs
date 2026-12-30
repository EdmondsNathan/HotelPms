using FluentValidation;
using HotelPms.Application.Guests.CreateGuest;
using HotelPms.Application.Guests.GetGuest;
using HotelPms.Application.Guests.UpdateGuest;
using HotelPms.Application.Memberships.CreateMembership;
using HotelPms.Application.Memberships.GetGuestMembership;
using HotelPms.Application.Memberships.GetMembership;
using HotelPms.Application.Memberships.UpdateMembership;
using HotelPms.Application.Properties.GetProperty;
using HotelPms.Application.Reservations;
using HotelPms.Application.Reservations.CreateReservation;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Application.Reservations.GetPropertyReservationByConfirmationCode;
using HotelPms.Application.Reservations.GetReservation;
using HotelPms.Application.Reservations.UpdateReservation;
using HotelPms.Application.Rooms.CreateRoom;
using HotelPms.Application.Rooms.GetPropertyRooms;
using HotelPms.Application.Rooms.GetRoom;
using HotelPms.Application.Rooms.GetRoomTypeRooms;
using HotelPms.Application.Rooms.UpdateRoom;
using HotelPms.Application.RoomTypes.CreateRoomType;
using HotelPms.Application.RoomTypes.GetPropertyRoomTypes;
using HotelPms.Application.RoomTypes.GetRoomType;
using HotelPms.Application.RoomTypes.UpdateRoomType;
using HotelPms.Business.Guests;
using HotelPms.Business.Memberships;
using HotelPms.Business.Reservations;
using HotelPms.Persistence.Reservations;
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

        services.AddScoped<
            IValidator<GetPropertyReservationByConfirmationCodeQuery>,
            GetPropertyReservationByConfirmationCodeQueryValidator>();
        services.AddScoped<GetPropertyReservationByConfirmationCodeHandler>();

        services.AddScoped<
            IValidator<SearchPropertyReservationsQuery>,
            SearchPropertyReservationsQueryValidator>();
        services.AddScoped<SearchPropertyReservationsHandler>();

        services.AddScoped<
            IValidator<UpdateReservationChanges>,
            UpdateReservationChangesValidator>();
        services.AddScoped<UpdateReservationHandler>();
        
        services.AddScoped<RoomTypeInventoryLock>();
        services.AddScoped<IReservationInventory, ReservationInventory>();
        services.AddScoped<ReservationBooking>();

        //Properties
        services.AddScoped<
            IValidator<GetPropertyQuery>,
            GetPropertyQueryValidator>();
        services.AddScoped<GetPropertyHandler>();

        // Guests
        services.AddScoped<GuestPolicy>();
        services.AddScoped<
            IValidator<CreateGuestCommand>,
            CreateGuestCommandValidator>();
        services.AddScoped<CreateGuestHandler>();

        services.AddScoped<
            IValidator<GetGuestQuery>,
            GetGuestQueryValidator>();
        services.AddScoped<GetGuestHandler>();

        services.AddScoped<
            IValidator<UpdateGuestChanges>,
            UpdateGuestChangesValidator>();
        services.AddScoped<UpdateGuestHandler>();

        // Memberships
        services.AddScoped<MembershipPolicy>();
        services.AddScoped<
            IValidator<CreateMembershipCommand>,
            CreateMembershipCommandValidator>();
        services.AddScoped<CreateMembershipHandler>();

        services.AddScoped<
            IValidator<GetMembershipQuery>,
            GetMembershipQueryValidator>();
        services.AddScoped<GetMembershipHandler>();

        services.AddScoped<
            IValidator<GetGuestMembershipQuery>,
            GetGuestMembershipQueryValidator>();
        services.AddScoped<GetGuestMembershipHandler>();

        services.AddScoped<
            IValidator<UpdateMembershipChanges>,
            UpdateMembershipChangesValidator>();
        services.AddScoped<UpdateMembershipHandler>();

        // Room Types
        services.AddScoped<
            IValidator<CreateRoomTypeCommand>,
            CreateRoomTypeCommandValidator>();
        services.AddScoped<CreateRoomTypeHandler>();

        services.AddScoped<
            IValidator<GetRoomTypeQuery>,
            GetRoomTypeQueryValidator>();
        services.AddScoped<GetRoomTypeHandler>();

        services.AddScoped<
            IValidator<GetPropertyRoomTypesQuery>,
            GetPropertyRoomTypesQueryValidator>();
        services.AddScoped<GetPropertyRoomTypesHandler>();

        services.AddScoped<
            IValidator<UpdateRoomTypeChanges>,
            UpdateRoomTypeChangesValidator>();
        services.AddScoped<UpdateRoomTypeHandler>();

        // Rooms
        services.AddScoped<
            IValidator<CreateRoomCommand>,
            CreateRoomCommandValidator>();
        services.AddScoped<CreateRoomHandler>();

        services.AddScoped<
            IValidator<GetRoomQuery>,
            GetRoomQueryValidator>();
        services.AddScoped<GetRoomHandler>();

        services.AddScoped<
            IValidator<GetRoomTypeRoomsQuery>,
            GetRoomTypeRoomsQueryValidator>();
        services.AddScoped<GetRoomTypeRoomsHandler>();

        services.AddScoped<
            IValidator<GetPropertyRoomsQuery>,
            GetPropertyRoomsQueryValidator>();
        services.AddScoped<GetPropertyRoomsHandler>();

        services.AddScoped<
            IValidator<UpdateRoomChanges>,
            UpdateRoomChangesValidator>();
        services.AddScoped<UpdateRoomHandler>();

        return services;
    }
}
