using HotelPms.Api.Endpoints;
using HotelPms.Application;
using HotelPms.Persistence.Context;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();

builder.Services.AddDbContext<HotelPmsDbContext>(
    options =>
        options.UseNpgsql(
            builder
                .Configuration
                .GetConnectionString("DefaultConnection")));

builder.Services.AddApplication();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();
    await db.Database.MigrateAsync();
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

app.Run();
