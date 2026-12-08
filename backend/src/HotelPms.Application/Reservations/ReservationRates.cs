using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations;

internal static class ReservationRates
{
    // Todo: Implement rate plans
    // Todo: Allow passing in a list of rates to avoid overwriting existing rates
    internal static List<Rate> Generate(DateOnly dateIn, DateOnly dateOut)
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
