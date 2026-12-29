using HotelPms.Domain.ValueObjects;

namespace HotelPms.Business.Reservations;

internal static class ReservationPricing
{
    internal static IReadOnlyList<Rate> Price(
        StayDates stay,
        IReadOnlyCollection<Rate>? retainedRates = null)
    {
        var existingRates = retainedRates?.ToDictionary(rate => rate.Date);

        return stay.OccupiedDates()
            .Select(date => existingRates is not null && existingRates.TryGetValue(date, out var rate)
                ? rate
                : PriceDate(date))
            .ToArray();
    }

    private static Rate PriceDate(DateOnly date) => new()
    {
        Date = date,
        Money = new Money { Amount = 50m, Currency = "USD" }
    };
}
