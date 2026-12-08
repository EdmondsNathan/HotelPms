using FluentValidation;

namespace HotelPms.Application.Reservations.UpdateReservation;

public class UpdateReservationCommandValidator
    : AbstractValidator<UpdateReservationCommand>
{
    public UpdateReservationCommandValidator()
    {
        RuleFor(x => x.ReservationId).NotEmpty();
        
        RuleFor(x => x.RoomTypeId)
            .Must(id => id != Guid.Empty)
            .WithMessage("Room Type Id must not be empty GUID.");

        RuleFor(x => x.DateOut)
            .GreaterThanOrEqualTo(x => x.DateIn)
            .When(x => x.DateIn.HasValue && x.DateOut.HasValue);
    }
}
