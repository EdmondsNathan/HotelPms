using FluentValidation;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations.CreateReservation;

public class CreateReservationCommandValidator
    : AbstractValidator<CreateReservationCommand>
{
    public CreateReservationCommandValidator()
    {
        RuleFor(x => x.GuestId).NotEmpty();

        RuleFor(x => x.RoomTypeId).NotEmpty();

        RuleFor(x => x.DateIn).NotEmpty();

        RuleFor(x => x.DateOut)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must((command, dateOut) => StayDates.AreInOrder(command.DateIn, dateOut))
            .WithMessage("Date Out cannot be earlier than Date In.");
    }
}
