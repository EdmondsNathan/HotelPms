namespace HotelPms.Domain.Entities;

public class MaintenanceRecord
{
    // Constructors
    public MaintenanceRecord(string description, DateOnly? scheduledDate = null, DateOnly? dateResolved = null, Room? room = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Id = Guid.NewGuid();
        Description = description;
        ScheduledDate = scheduledDate;
        DateResolved = dateResolved;
        Room = room;
    }

    // Ef Core Constructor
    private MaintenanceRecord() { }

    // Primary Key
    public Guid Id { get; private set; }

    // Foreign Keys
    public Guid? RoomId { get; private set; }

    // Navigation Properties
    public Room? Room { get; private set; }

    // Value Objects
    public DateOnly? ScheduledDate { get; private set; }
    public DateOnly? DateResolved { get; private set; }
    public string Description { get; private set; } = null!;
}
