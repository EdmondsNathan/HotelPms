using FluentValidation;
using HotelPms.Application.Common;
using HotelPms.Domain.Entities;
using HotelPms.Business.Guests;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Guests.CreateGuest;

public class CreateGuestHandler(
    HotelPmsDbContext dbContext,
    GuestPolicy guestPolicy,
    IValidator<CreateGuestCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateGuestCommand> _validator = validator;

    public async Task<ValidatedResult<Guid, GuestValidationError>> HandleAsync(
        CreateGuestCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validate command
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return new GuestValidationError(validation);
        }

        // Evaluate Guest Details
        var decision = guestPolicy.EvaluateCreate(command.Name.ToDetails(), command.ContactInfo.ToDetails());
        return decision switch
        {
            ApprovedGuestDetails details => await SaveGuestAsync(details),
            ContactMethodRequired rejection => rejection.ToValidationError()
        };

        async Task<Guid> SaveGuestAsync(ApprovedGuestDetails details)
        {
            var guest = new Guest(details.Name, details.ContactInfo);
            _dbContext.Guests.Add(guest);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return guest.Id;
        }
    }
}
