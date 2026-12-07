using System.Data;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using HotelPms.Domain.Entities;
using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Reservations.CreateReservation;

public class CreateReservationHandler(
    HotelPmsDbContext dbContext,
    IValidator<CreateReservationCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateReservationCommand> _validator = validator;

    public async Task<Guid> HandleAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validate command
        await _validator.ValidateAndThrowAsync(
            command,
            cancellationToken);

        // Begin transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var guest = await _dbContext.Guests.FindAsync(
            [command.GuestId],
            cancellationToken)
            ?? throw new KeyNotFoundException($"Guest {command.GuestId} was not found.");

        var property = await _dbContext.Properties.FindAsync(
            [command.PropertyId],
            cancellationToken)
            ?? throw new KeyNotFoundException($"Property {command.PropertyId} was not found.");

        // Hold the room type lock through availability check and commit to prevent overbooking
        var roomType = await GetRoomTypeForUpdateAsync(command.RoomTypeId, cancellationToken);

        var reservation = new Reservation(
            guest,
            property,
            roomType,
            command.DateIn,
            command.DateOut,
            GenerateRates(command.DateIn, command.DateOut));

        // Todo: Move before var reservation
        await EnsureRoomTypeAvailabilityAsync(command, cancellationToken);

        // Save reservation and commit transaction
        _dbContext.Reservations.Add(reservation);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return reservation.Id;
    }

    private async Task<RoomType> GetRoomTypeForUpdateAsync(
        Guid roomTypeId,
        CancellationToken cancellationToken)
    {
        return (await _dbContext.RoomTypes
            .FromSql($"""
                SELECT *
                FROM "RoomTypes"
                WHERE "Id" = {roomTypeId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken))
            .SingleOrDefault()
            ?? throw new KeyNotFoundException($"Room Type {roomTypeId} was not found.");
    }

    private static List<Rate> GenerateRates(DateOnly dateIn, DateOnly dateOut)
    {
        var rates = new List<Rate>();
        var rateCount = dateOut == dateIn ? 1 : dateOut.DayNumber - dateIn.DayNumber;

        foreach (var i in Enumerable.Range(0, rateCount))
        {
            rates.Add(new Rate
            {
                Date = dateIn.AddDays(i),
                Money = new Money { Amount = 50m, Currency = "USD" }
            });
        }

        return rates;
    }

    private async Task EnsureRoomTypeAvailabilityAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken)
    {
        var roomCount = await _dbContext.Rooms.CountAsync(
            room => room.RoomTypeId == command.RoomTypeId,
            cancellationToken);

        if (roomCount == 0)
        {
            throw new RoomTypeUnavailableException();
        }

        var lastOccupiedDate = command.DateIn == command.DateOut
            ? command.DateIn
            : command.DateOut.AddDays(-1);

        var fullyBooked = await _dbContext.Reservations
            .Where(reservation => reservation.RoomTypeId == command.RoomTypeId
                && (reservation.ReservationStatus == ReservationStatus.Upcoming
                    || reservation.ReservationStatus == ReservationStatus.InHouse))
            // Reservation has one rate per occupied date,
            // so counting rates gives the booked room count for that date
            .SelectMany(reservation => reservation.Rates)
            .Where(rate => rate.Date >= command.DateIn && rate.Date <= lastOccupiedDate)
            .GroupBy(rate => rate.Date)
            .AnyAsync(night => night.Count() >= roomCount, cancellationToken);

        if (fullyBooked)
        {
            throw new RoomTypeUnavailableException();
        }
    }
}
