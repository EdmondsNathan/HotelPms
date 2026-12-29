using FluentValidation;
using HotelPms.Domain.ValueObjects;

namespace HotelPms.Application.Reservations.UpdateReservation;

public class UpdateReservationChangesValidator
    : AbstractValidator<UpdateReservationChanges>
{
    public UpdateReservationChangesValidator()
    {
        RuleFor(x => x.RoomTypeId)
            .Must(id => id != Guid.Empty)
            .WithMessage("Room Type Id must not be empty GUID.");

        RuleFor(x => x.RoomId)
            .NotEqual(Guid.Empty)
            .WithMessage("Room Id must not be empty GUID.");

        RuleFor(x => x.DateOut)
            .Must((changes, dateOut) => !changes.DateIn.HasValue || !dateOut.HasValue
                || StayDates.AreInOrder(changes.DateIn.Value, dateOut.Value))
            .WithMessage("Date Out cannot be earlier than Date In.");
    }
}
