using FluentValidation;

namespace HotelPms.Application.Guests.GetGuest;

public class GetGuestQueryValidator
    : AbstractValidator<GetGuestQuery>
{
    public GetGuestQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
