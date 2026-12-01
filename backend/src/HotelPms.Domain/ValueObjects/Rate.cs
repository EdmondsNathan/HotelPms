namespace HotelPms.Domain.ValueObjects;

public record Rate
{
    // Properties
    public required DateOnly Date { get; init; }
    public required Money Money { get; init; }
}
