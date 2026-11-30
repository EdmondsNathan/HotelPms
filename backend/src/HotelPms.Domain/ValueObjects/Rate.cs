namespace HotelPms.Domain.ValueObjects;

public record Rate
{
    // Value Objects
    public required DateOnly Date { get; init; }
    public required Money Money { get; init; }
}
