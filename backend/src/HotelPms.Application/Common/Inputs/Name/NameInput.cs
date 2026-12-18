using System.ComponentModel.DataAnnotations;

namespace HotelPms.Application.Common.Inputs.Name;

public record NameInput
{
    [Required]
    public required string FirstName { get; init; }

    [Required]
    public required string LastName { get; init; }
}
