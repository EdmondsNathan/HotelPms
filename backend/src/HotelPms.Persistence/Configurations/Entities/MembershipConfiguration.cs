using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("Memberships");

        // Identity
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.MembershipNumber)
            .HasMaxLength(20)
            .HasDefaultValueSql("""'M' || nextval('"MembershipNumbers"')::text""");
        builder.HasIndex(m => m.MembershipNumber).IsUnique();

        // Scalar Properties
        builder.Property(m => m.MembershipTier);

        // Relationships
        builder.HasOne(m => m.Guest)
            .WithOne(g => g.Membership)
            .HasForeignKey<Membership>(m => m.GuestId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
