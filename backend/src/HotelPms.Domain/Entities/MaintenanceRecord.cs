namespace HotelPms.Domain.Entities;

public class MaintenanceRecord
{
    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public DateOnly? ScheduledDate { get; private set; }
    public DateOnly? DateResolved { get; private set; }
    public string Description { get; private set; } = null!;

    // Relationships
    public Guid? RoomId { get; private set; }
    public Room? Room { get; private set; }

    // Constructors
    // Todo: Update constructor
    public MaintenanceRecord(
        string description,
        DateOnly? scheduledDate = null,
        DateOnly? dateResolved = null,
        Room? room = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Id = Guid.CreateVersion7();
        Description = description;
        ScheduledDate = scheduledDate;
        DateResolved = dateResolved;
        Room = room;
    }

    // Ef Core Constructor
    private MaintenanceRecord() { }
}
