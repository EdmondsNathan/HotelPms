using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Domain.Entities;

public class Reservation
{
    // Primary Keys
    public Guid Id { get; private set; }

    // Relationships
    public Guid GuestId { get; private set; }
    public Guest Guest { get; private set; } = null!;

    public Guid PropertyId { get; private set; }
    public Property Property { get; private set; } = null!;

    public Guid? RoomId { get; private set; }
    public Room? Room { get; private set; }

    public Guid RoomTypeId { get; private set; }
    public RoomType RoomType { get; private set; } = null!;

    // Value Objects
    public DateOnly DateIn { get; private set; }
    public DateOnly DateOut { get; private set; }
    public ICollection<Rate> Rates { get; private set; } = [];

    // Enums
    public ReservationStatus ReservationStatus { get; private set; }

    // Constructors
    // Todo: Update constructor
    public Reservation(DateOnly dateIn, DateOnly dateOut, Guest guest, ReservationStatus reservationStatus, ICollection<Rate> rates)
    {
        // Validation
        ArgumentNullException.ThrowIfNull(guest);
        ArgumentNullException.ThrowIfNull(rates);

        if (dateOut < dateIn)
        {
            throw new ArgumentException("Date Out cannot be earlier than Date In.", nameof(dateOut));
        }

        if (!Enum.IsDefined(reservationStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(reservationStatus));
        }

        ValidateRates(dateIn, dateOut, rates);

        // Primary Key
        Id = Guid.CreateVersion7();

        // Relationships
        // GuestId = guestId;
        Guest = guest;

        // PropertyId = propertyId;
        // Property = property;

        // RoomId = roomId;
        // Room = room;
        
        // Value Objects
        DateIn = dateIn;
        DateOut = dateOut;

        // Enums
        ReservationStatus = reservationStatus;
        Rates = [.. rates];
    }

    // Ef Core constructor
    private Reservation() { } 

    // Methods
    private static void ValidateRates(DateOnly dateIn, DateOnly dateOut, ICollection<Rate> rates)
    {
        var rateCount = dateOut == dateIn ? 1 : dateOut.DayNumber - dateIn.DayNumber;

        if (rates.Count != rateCount)
        {
            throw new ArgumentException("There must be exactly one rate per date.", nameof(rates));
        }

        if (rates.Any(rate => rate is null))
        {
            throw new ArgumentException("Rates cannot contain null elements.", nameof(rates));
        }

        var dates = Enumerable.Range(0, rateCount).Select(dateIn.AddDays).ToHashSet();

        if (rates.Select(rate => rate.Date).Distinct().Count() != rates.Count)
        {
            throw new ArgumentException("There must not be duplicate rate dates.", nameof(rates));
        }

        if (!rates.All(rate => dates.Contains(rate.Date)))
        {
            throw new ArgumentException("There must be a rate for every date.", nameof(rates));
        }
    }
}
