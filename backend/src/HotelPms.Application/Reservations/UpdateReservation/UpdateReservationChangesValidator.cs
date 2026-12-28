using FluentValidation;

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
            .GreaterThanOrEqualTo(x => x.DateIn)
            .When(x => x.DateIn.HasValue && x.DateOut.HasValue);
    }
}
