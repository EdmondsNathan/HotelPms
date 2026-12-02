using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
    {
        builder.ToTable("MaintenanceRecords");

        // Identity
        builder.HasKey(mr => mr.Id);
        builder.Property(mr => mr.Id).ValueGeneratedNever();

        // Scalar Properties
        builder.Property(mr => mr.ScheduledDate);
        builder.Property(mr => mr.DateResolved);
        builder.Property(mr => mr.Description).HasMaxLength(500);

        // Relationships
        builder.HasOne(mr => mr.Room)
            .WithMany()
            .HasForeignKey(mr => mr.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
