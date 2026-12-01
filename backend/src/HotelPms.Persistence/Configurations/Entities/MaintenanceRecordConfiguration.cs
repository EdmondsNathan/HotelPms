using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations.Entities;

public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
    {
        builder.ToTable("MaintenanceRecords");

        // Primary Key
        builder.HasKey(mr => mr.Id);
        builder.Property(mr => mr.Id).ValueGeneratedNever();

        // Relationships
        builder.HasOne(mr => mr.Room)
            .WithMany()
            .HasForeignKey(mr => mr.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        // Value Objects
        builder.Property(mr => mr.ScheduledDate);
        builder.Property(mr => mr.DateResolved);
        builder.Property(mr => mr.Description).IsRequired().HasMaxLength(500);
    }
}
