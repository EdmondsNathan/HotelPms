using HotelPms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPms.Persistence.Configurations;

public class MaintenanceRecordConfiguration : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
    {
        builder.ToTable("MaintenanceRecords");

        builder.HasKey(mr => mr.Id);

        builder.Property(mr => mr.Id).ValueGeneratedNever();

        builder.HasOne(mr => mr.Room)
            .WithMany()
            .HasForeignKey(mr => mr.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(mr => mr.ScheduledDate);

        builder.Property(mr => mr.DateResolved);

        builder.Property(mr => mr.DateResolved);

        builder.Property(mr => mr.Description).IsRequired().HasMaxLength(500);
    }
}
