namespace HotelPms.Domain.Entities;

public class MaintenanceRecord
{
    // Constants
    public const int MaxDescriptionLength = 500;

    // Identity
    public Guid Id { get; private set; }

    // Scalar Properties
    public string Description { get; private set; } = null!;
    public bool BlocksRoom { get; private set; }
    public DateOnly? ScheduledStartDate { get; private set; }
    public DateOnly? ScheduledEndDate { get; private set; }
    public DateOnly? DateResolved { get; private set; }

    // Relationships
    public Guid? RoomId { get; private set; }
    public Room? Room { get; private set; }

    // Constructors
    // Todo: Update constructor
    public MaintenanceRecord(
        string description,
        bool blocksRoom = false,
        DateOnly? scheduledStartDate = null,
        DateOnly? scheduledEndDate = null,
        Room? room = null)
    {
        // Validation
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (blocksRoom && room is null)
        {
            throw new ArgumentNullException(
                nameof(room),
                "A room is required when blocking room availability.");
        }

        if ((blocksRoom || scheduledEndDate is not null) && scheduledStartDate is null)
        {
            throw new ArgumentNullException(
                nameof(scheduledStartDate),
                "A scheduled start date is required when blocking a room or specifying a scheduled end date.");
        }

        if (scheduledEndDate < scheduledStartDate)
        {
            throw new ArgumentException(
                "The scheduled end date cannot precede the start date.",
                nameof(scheduledEndDate));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(description.Length, MaxDescriptionLength, nameof(description));

        // Construction
        Id = Guid.CreateVersion7();
        Description = description;
        BlocksRoom = blocksRoom;
        ScheduledStartDate = scheduledStartDate;
        ScheduledEndDate = scheduledEndDate;
        Room = room;
        RoomId = room?.Id;
    }

    // Ef Core Constructor
    private MaintenanceRecord() { }
}
