using FluentValidation;
using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;

namespace HotelPms.Application.Guests.CreateGuest;

public class CreateGuestHandler(
    HotelPmsDbContext dbContext,
    IValidator<CreateGuestCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateGuestCommand> _validator = validator;

    public async Task<GuestResult<Guid>> HandleAsync(
        CreateGuestCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validate command
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return new GuestValidationError(validation);
        }

        // Guest Construction
        var name = new Name(command.Name.FirstName, command.Name.LastName);

        var contactInfo = command.ContactInfo;
        var address = contactInfo.Address is { } addressInput
            ? new Address(
                addressInput.Line1,
                addressInput.Line2,
                addressInput.City,
                addressInput.Region,
                addressInput.PostalCode,
                addressInput.Country)
            : null;

        var phoneNumber = contactInfo.PhoneNumber is not null
            ? new PhoneNumber(contactInfo.PhoneNumber)
            : null;

        var emailAddress = contactInfo.EmailAddress is not null
            ? new EmailAddress(contactInfo.EmailAddress)
            : null;

        var guest = new Guest(name, new ContactInfo(address, phoneNumber, emailAddress));

        // Save guest
        _dbContext.Guests.Add(guest);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return guest.Id;
    }
}
