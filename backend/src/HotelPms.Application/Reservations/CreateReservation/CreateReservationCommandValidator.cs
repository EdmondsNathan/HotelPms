using FluentValidation;

namespace HotelPms.Application.Reservations.CreateReservation;

public class CreateReservationCommandValidator
    : AbstractValidator<CreateReservationCommand>
{
    public CreateReservationCommandValidator()
    {
        RuleFor(x => x.GuestId).NotEmpty();

        RuleFor(x => x.PropertyId).NotEmpty();

        RuleFor(x => x.RoomTypeId).NotEmpty();

        RuleFor(x => x.DateIn).NotEmpty();

        RuleFor(x => x.DateOut)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.DateIn);
    }
}
