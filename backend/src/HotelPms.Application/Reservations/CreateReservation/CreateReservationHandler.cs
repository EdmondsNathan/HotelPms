using FluentValidation;
using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Reservations.CreateReservation;

public class CreateReservationHandler
{
    private readonly HotelPmsDbContext _dbContext;
    private readonly IValidator<CreateReservationCommand> _validator;

    public CreateReservationHandler(
            HotelPmsDbContext dbContext,
            IValidator<CreateReservationCommand> validator)
    {
        _dbContext = dbContext;
        _validator = validator;
    }

    public async Task<Guid> HandleAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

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

        var reservation = new Reservation(
            guest,
            property,
            roomType,
            command.DateIn,
            command.DateOut,
            rates);

        _dbContext.Reservations.Add(reservation);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return reservation.Id;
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
