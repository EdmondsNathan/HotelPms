using System.Text.Json.Serialization;
using HotelPms.Api.Endpoints;
using HotelPms.Application;
using HotelPms.Application.Reservations.SearchPropertyReservations;
using HotelPms.Persistence.Context;
using HotelPms.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter<ReservationsDateFilter>());
});

builder.Services.AddDbContext<HotelPmsDbContext>(
    options =>
        options.UseNpgsql(
            builder
                .Configuration
                .GetConnectionString("DefaultConnection")));

builder.Services.AddApplication();

var app = builder.Build();

var applyMigrations = app.Configuration.GetValue<bool>("Database:ApplyMigrations");
var seedDemoData = app.Environment.IsDevelopment()
    && app.Configuration.GetValue<bool>("Database:SeedDemoData");

if (applyMigrations || seedDemoData)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();

    if (applyMigrations)
    {
        await db.Database.MigrateAsync();
    }

    if (seedDemoData)
    {
        await DemoDataSeeder.SeedAsync(db);
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
{
    app.UseHttpsRedirection();
}

// API
app.MapReservationEndpoints();
app.MapPropertyEndpoints();
app.MapGuestEndpoints();
app.MapMembershipEndpoints();
app.MapRoomTypeEndpoints();
app.MapRoomEndpoints();

app.Run();
