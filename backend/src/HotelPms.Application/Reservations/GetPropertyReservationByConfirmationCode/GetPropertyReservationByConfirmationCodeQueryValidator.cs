using FluentValidation;

namespace HotelPms.Application.Reservations.GetPropertyReservationByConfirmationCode;

public sealed class GetPropertyReservationByConfirmationCodeQueryValidator : AbstractValidator<GetPropertyReservationByConfirmationCodeQuery>
{
    public GetPropertyReservationByConfirmationCodeQueryValidator()
    {
        RuleFor(query => query.Id).NotEmpty();
        RuleFor(query => query.Code).NotEmpty().Matches(@"\A[Rr][0-9]{8}\z");
    }
}
