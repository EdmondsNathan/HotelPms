using HotelPms.Domain.Entities;
using HotelPms.Domain.ValueObjects;
using HotelPms.Persistence.Configurations.Converters;
using Microsoft.EntityFrameworkCore;

namespace HotelPms.Persistence.Context;

public class HotelPmsDbContext(DbContextOptions<HotelPmsDbContext> options) : DbContext(options)
{
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<EmailAddress>()
            .HaveConversion<EmailAddressConverter>()
            .HaveMaxLength(EmailAddress.MaxLength);

        configurationBuilder.Properties<PhoneNumber>()
            .HaveConversion<PhoneNumberConverter>()
            .HaveMaxLength(PhoneNumber.MaxLength);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasSequence<long>("MembershipNumbers").StartsAt(100001);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HotelPmsDbContext).Assembly);
    }
}
