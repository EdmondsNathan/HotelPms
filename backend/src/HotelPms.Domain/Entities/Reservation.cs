using HotelPms.Domain.Enums;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Domain.Entities;

public class Reservation
{
    // Identity
    public Guid Id { get; private set; }
    public string ConfirmationCode { get; private set; } = null!;

    // Scalar Properties
    public DateOnly DateIn { get; private set; }
    public DateOnly DateOut { get; private set; }
    public ReservationStatus ReservationStatus { get; private set; }

    // Value Objects
    private List<Rate> _rates = [];
    public IReadOnlyCollection<Rate> Rates => _rates.AsReadOnly();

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
        IEnumerable<Rate> rates,
        ReservationStatus reservationStatus = ReservationStatus.Upcoming,
        Room? room = null)
    {
        // Validation
        ArgumentNullException.ThrowIfNull(guest);
        ArgumentNullException.ThrowIfNull(roomType);
        ArgumentNullException.ThrowIfNull(rates);

        ValidateRoom(reservationStatus, roomType, room);

        var stay = new StayDates(dateIn, dateOut);

        if (!Enum.IsDefined(reservationStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(reservationStatus));
        }

        var validatedRates = ValidateRates(stay, rates);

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
        _rates = validatedRates;
    }

    // Ef Core Constructor
    private Reservation() { }

    // Methods
    public void UpdateStay(RoomType roomType, Room? room, DateOnly dateIn, DateOnly dateOut, IEnumerable<Rate> rates)
    {
        ValidateRoom(ReservationStatus, roomType, room);

        var stay = new StayDates(dateIn, dateOut);

        var validatedRates = ValidateRates(stay, rates);

        Room = room;
        RoomId = room?.Id;
        RoomType = roomType;
        RoomTypeId = roomType.Id;
        DateIn = dateIn;
        DateOut = dateOut;
        _rates = validatedRates;
    }

    private static void ValidateRoom(ReservationStatus status, RoomType roomType, Room? room)
    {
        if (status == ReservationStatus.InHouse && room is null)
        {
            throw new ArgumentException("In House reservations must have an assigned room.", nameof(room));
        }

        if (room is not null && (room.RoomTypeId != roomType.Id || room.PropertyId != roomType.PropertyId))
        {
            throw new ArgumentException("Room must match the reservation's room type and property.", nameof(room));
        }
    }

    private static List<Rate> ValidateRates(StayDates stay, IEnumerable<Rate> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);
        var snapshot = rates.ToList();

        if (snapshot.Count != stay.OccupiedDateCount)
        {
            throw new ArgumentException("There must be exactly one rate per date.", nameof(rates));
        }

        if (snapshot.Any(rate => rate is null))
        {
            throw new ArgumentException("Rates cannot contain null elements.", nameof(rates));
        }

        if (snapshot.Select(rate => rate.Date).Distinct().Count() != snapshot.Count)
        {
            throw new ArgumentException("There must not be duplicate rate dates.", nameof(rates));
        }

        if (!snapshot.All(rate => rate.Date >= stay.FirstOccupiedDate && rate.Date <= stay.LastOccupiedDate))
        {
            throw new ArgumentException("There must be a rate for every date.", nameof(rates));
        }

        return snapshot;
    }
}
