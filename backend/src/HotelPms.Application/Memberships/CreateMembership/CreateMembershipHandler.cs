using System.Data;
using FluentValidation;
using FluentValidation.Results;
using HotelPms.Business.Memberships;
using HotelPms.Domain.Entities;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HotelPms.Application.Memberships.CreateMembership;

public class CreateMembershipHandler(
    HotelPmsDbContext dbContext,
    MembershipPolicy membershipPolicy,
    IValidator<CreateMembershipCommand> validator)
{
    private readonly HotelPmsDbContext _dbContext = dbContext;
    private readonly IValidator<CreateMembershipCommand> _validator = validator;

    public async Task<MembershipResult<CreateMembershipResponse>> HandleAsync(
        Guid guestId,
        CreateMembershipCommand command,
        CancellationToken cancellationToken = default)
    {
        // Validate command
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (guestId == Guid.Empty)
        {
            validation.Errors.Insert(0, new ValidationFailure(
                "GuestId", "Guest Id must not be empty."));
        }

        if (!validation.IsValid)
        {
            return new MembershipValidationError(validation);
        }

        // Hold the guest row lock through creation to prevent duplicate memberships.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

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
            return new MembershipNotFound($"Guest {guestId} was not found.");
        }

        var guest = await _dbContext.Guests
            .Include(guest => guest.Membership)
            .SingleAsync(guest => guest.Id == guestId, cancellationToken);

        if (membershipPolicy.EvaluateCreate(guest) is MembershipRejection.GuestAlreadyHasMembership)
        {
            return AlreadyHasMembership(guestId);
        }

        var membership = new Membership(command.MembershipTier, guest);
        _dbContext.Memberships.Add(membership);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Memberships_GuestId"
        })
        {
            return AlreadyHasMembership(guestId);
        }

        return new CreateMembershipResponse(membership.Id, membership.MembershipNumber);
    }

    private static MembershipConflict AlreadyHasMembership(Guid guestId) =>
        new($"Guest {guestId} already has a membership.");
}
