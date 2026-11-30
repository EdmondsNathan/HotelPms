using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations;

public class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("Memberships");

        // Primary Key
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        // Navigation Properties & Foreign Keys
        builder.HasOne(m => m.Guest)
            .WithOne(g => g.Membership)
            .HasForeignKey<Membership>(m => m.GuestId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enums
        builder.Property(m => m.MembershipTier).IsRequired();

    }
} 
