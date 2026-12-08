using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Domain.Entities;

public class Reservation
{
    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public DateOnly DateIn { get; private set; }
    public DateOnly DateOut { get; private set; }
    public ReservationStatus ReservationStatus { get; private set; }

    // Value Objects
    public ICollection<Rate> Rates { get; private set; } = [];

    // Relationships
    public Guid GuestId { get; private set; }
    public Guest Guest { get; private set; } = null!;

    public Guid? RoomId { get; private set; }
    public Room? Room { get; private set; }

    public Guid RoomTypeId { get; private set; }
    public RoomType RoomType { get; private set; } = null!;

    // Constructors
    public Reservation(
        Guest guest,
        RoomType roomType,
        DateOnly dateIn,
        DateOnly dateOut,
        ICollection<Rate> rates,
        ReservationStatus reservationStatus = ReservationStatus.Upcoming,
        Room? room = null)
    {
        // Validation
        ArgumentNullException.ThrowIfNull(guest);
        ArgumentNullException.ThrowIfNull(roomType);
        ArgumentNullException.ThrowIfNull(rates);

        if (room is not null)
        {
            if (room.RoomTypeId != roomType.Id)
            {
                throw new ArgumentException("Room must be the same type as RoomType.", nameof(room));
            }
        }

        if (dateOut < dateIn)
        {
            throw new ArgumentException("Date Out cannot be earlier than Date In.", nameof(dateOut));
        }

        if (!Enum.IsDefined(reservationStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(reservationStatus));
        }

        ValidateRates(dateIn, dateOut, rates);

        // Construction
        // Primary Key
        Id = Guid.CreateVersion7();

        // Relationships
        Guest = guest;
        GuestId = guest.Id;

        Room = room;
        RoomId = room?.Id;

        RoomType = roomType;
        RoomTypeId = roomType.Id;

        // Value Objects
        DateIn = dateIn;
        DateOut = dateOut;

        // Enums
        ReservationStatus = reservationStatus;
        Rates = [.. rates];
    }

    // Ef Core Constructor
    private Reservation() { }

    // Methods
    public void UpdateStay(RoomType roomType, DateOnly dateIn, DateOnly dateOut, ICollection<Rate> rates)
    {
        if (ReservationStatus != ReservationStatus.Upcoming)
        {
            throw new InvalidOperationException("Only upcoming reservations can be updated.");
        }

        if (dateOut < dateIn)
        {
            throw new ArgumentException("Date Out cannot be earlier than Date In.", nameof(dateOut));
        }

        ValidateRates(dateIn, dateOut, rates);

        if (roomType.Id != RoomTypeId)
        {
            Room = null;
            RoomId = null;
        }

        RoomType = roomType;
        RoomTypeId = roomType.Id;
        DateIn = dateIn;
        DateOut = dateOut;
        Rates = [.. rates];
    }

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
