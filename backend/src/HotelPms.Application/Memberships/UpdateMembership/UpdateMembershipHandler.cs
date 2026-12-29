using System.Data;
using FluentValidation;
using HotelPms.Application.Common;
using FluentValidation.Results;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Application.Memberships.UpdateMembership;

public class UpdateMembershipHandler(
    HotelPmsDbContext dbContext,
    IValidator<UpdateMembershipChanges> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<UpdateMembershipChanges> _validator = validator;

    public async Task<ResourceResult<MembershipResponse, MembershipValidationError, MembershipNotFound>> HandleAsync(
        Guid membershipId,
        UpdateMembershipChanges changes,
        CancellationToken cancellationToken)
    {
        // Validation
        var validation = await _validator.ValidateAsync(changes, cancellationToken);
        if (membershipId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "MembershipId", "Membership Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new MembershipValidationError(validation);
        }

        // Begin Transaction
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        // Load the membership after acquiring its row lock.
        var lockedIds = await _dbContext.Database
            .SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "Memberships"
                WHERE "Id" = {membershipId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
        if (lockedIds.Count == 0)
        {
            return new MembershipNotFound($"Membership {membershipId} was not found.");
        }

        var membership = await _dbContext.Memberships.SingleAsync(
            membership => membership.Id == membershipId,
            cancellationToken);

        if (changes.MembershipTier is { } membershipTier && membershipTier != membership.MembershipTier)
        {
            membership.UpdateTier(membershipTier);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return MembershipResponse.FromMembership(membership);
    }
}
