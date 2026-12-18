using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Guests.UpdateGuest;

public class UpdateGuestHandler(
    HotelPmsDbContext dbContext,
    IValidator<UpdateGuestChanges> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<UpdateGuestChanges> _validator = validator;

    public async Task<GuestResult<GuestResponse>> HandleAsync(
        Guid guestId,
        UpdateGuestChanges changes,
        CancellationToken cancellationToken)
    {
        // Validation
        var validation = await _validator.ValidateAsync(changes, cancellationToken);
        if (guestId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "GuestId", "Guest Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new GuestValidationError(validation);
        }

        // Begin Transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        // Load the guest after locking its row so concurrent updates use the latest values.
        var lockedIds = await _dbContext.Database
            .SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "Guests"
                WHERE "Id" = {guestId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
        if (lockedIds.Count == 0)
        {
            return new GuestNotFound($"Guest {guestId} was not found.");
        }

        var guest = await _dbContext.Guests.SingleAsync(
            guest => guest.Id == guestId,
            cancellationToken);

        var name = changes.Name is { } nameInput
            ? new Name(nameInput.FirstName, nameInput.LastName)
            : guest.Name;

        var contactInfo = guest.ContactInfo;
        if (changes.ContactInfo is { } contactInfoInput)
        {
            var address = contactInfoInput.Address is { } addressInput
                ? new Address(
                    addressInput.Line1,
                    addressInput.Line2,
                    addressInput.City,
                    addressInput.Region,
                    addressInput.PostalCode,
                    addressInput.Country)
                : null;

            var phoneNumber = contactInfoInput.PhoneNumber is not null
                ? new PhoneNumber(contactInfoInput.PhoneNumber)
                : null;

            var emailAddress = contactInfoInput.EmailAddress is not null
                ? new EmailAddress(contactInfoInput.EmailAddress)
                : null;

            contactInfo = new ContactInfo(address, phoneNumber, emailAddress);
        }

        if (name != guest.Name || contactInfo != guest.ContactInfo)
        {
            guest.UpdateDetails(name, contactInfo);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return GuestResponse.FromGuest(guest);
    }
}
