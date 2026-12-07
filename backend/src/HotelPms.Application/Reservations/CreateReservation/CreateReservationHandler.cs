using System.Data;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using HotelPms.Domain.Entities;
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
        await _validator.ValidateAndThrowAsync(
            command,
            cancellationToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        var reservation = await BuildReservationAsync(
            command,
            cancellationToken);

        _dbContext.Reservations.Add(reservation);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return reservation.Id;
    }

    private async Task<Reservation> BuildReservationAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken)
    {
        var guest = await _dbContext.Guests.FindAsync(
            [command.GuestId],
            cancellationToken)
            ?? throw new KeyNotFoundException($"Guest {command.GuestId} was not found.");

        var property = await _dbContext.Properties.FindAsync(
            [command.PropertyId],
            cancellationToken)
            ?? throw new KeyNotFoundException($"Property {command.PropertyId} was not found.");

        var roomType = await _dbContext.RoomTypes.FindAsync(
            [command.RoomTypeId],
            cancellationToken)
            ?? throw new KeyNotFoundException($"Room Type {command.RoomTypeId} was not found.");

        var rates = GenerateRates(command.DateIn, command.DateOut);

        return new Reservation(
            guest,
            property,
            roomType,
            command.DateIn,
            command.DateOut,
            rates);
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
}
