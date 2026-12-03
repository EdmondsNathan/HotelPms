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
        builder.Property(mr => mr.Description).HasMaxLength(MaintenanceRecord.MaxDescriptionLength);
        builder.Property(mr => mr.BlocksRoom);
        builder.Property(mr => mr.ScheduledStartDate);
        builder.Property(mr => mr.ScheduledEndDate);
        builder.Property(mr => mr.DateResolved);

        // Relationships
        builder.HasOne(mr => mr.Room)
            .WithMany()
            .HasForeignKey(mr => mr.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
