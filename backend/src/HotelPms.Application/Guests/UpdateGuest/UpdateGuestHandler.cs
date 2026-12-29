using System.Data;
using FluentValidation;
using HotelPms.Application.Common;
using FluentValidation.Results;
using HotelPms.Business.Guests;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Guests.UpdateGuest;

public class UpdateGuestHandler(
    HotelPmsDbContext dbContext,
    GuestPolicy guestPolicy,
    IValidator<UpdateGuestChanges> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<UpdateGuestChanges> _validator = validator;

    public async Task<ResourceResult<GuestResponse, GuestValidationError, GuestNotFound>> HandleAsync(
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

        // Evaluate Replacement Details
        var decision = guestPolicy.EvaluateUpdate(
            guest, changes.Name?.ToDetails(), changes.ContactInfo?.ToDetails());
        return decision switch
        {
            ApprovedGuestDetails details => await ApplyChangesAsync(details),
            ContactMethodRequired rejection => rejection.ToValidationError()
        };

        async Task<GuestResponse> ApplyChangesAsync(ApprovedGuestDetails details)
        {
            if (details.Name != guest.Name || details.ContactInfo != guest.ContactInfo)
            {
                guest.UpdateDetails(details.Name, details.ContactInfo);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return GuestResponse.FromGuest(guest);
        }
    }
}
