using FluentValidation;

namespace HotelPms.Application.Reservations.GetReservation;

public class GetReservationQueryValidator
    : AbstractValidator<GetReservationQuery>
{
    public GetReservationQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
