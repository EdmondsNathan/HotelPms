namespace HotelPms.Domain.ValueObjects;

public sealed record StayDates
{
    public DateOnly DateIn { get; }
    public DateOnly DateOut { get; }

    public bool IsDayUse => DateIn == DateOut;
    public DateOnly FirstOccupiedDate => DateIn;
    public DateOnly LastOccupiedDate => IsDayUse ? DateIn : DateOut.AddDays(-1);
    public int OccupiedDateCount => LastOccupiedDate.DayNumber - FirstOccupiedDate.DayNumber + 1;

    public StayDates(DateOnly dateIn, DateOnly dateOut)
    {
        if (!AreInOrder(dateIn, dateOut))
        {
            throw new ArgumentException("Date Out cannot be earlier than Date In.", nameof(dateOut));
        }

        DateIn = dateIn;
        DateOut = dateOut;
    }

    public static bool AreInOrder(DateOnly dateIn, DateOnly dateOut) => dateIn <= dateOut;

    public IEnumerable<DateOnly> OccupiedDates() =>
        Enumerable.Range(0, OccupiedDateCount).Select(FirstOccupiedDate.AddDays);
}
