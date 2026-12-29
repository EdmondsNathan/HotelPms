using HotelPms.Api.Configuration;
using HotelPms.Api.Endpoints;
using HotelPms.Application;
using HotelPms.Persistence.Context;
using HotelPms.Persistence.Seeding;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi(options =>
{
    options.AddSchemaTransformer((schema, context, _) =>
    {
        if (typeof(ProblemDetails).IsAssignableFrom(context.JsonTypeInfo.Type))
        {
            schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
            schema.Properties["code"] = new OpenApiSchema { Type = JsonSchemaType.String };
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        if (context.ProblemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            context.ProblemDetails.Extensions["code"] = "internal_error";
        }
    };
});
builder.Services.ConfigureApiJsonOptions();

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
app.UseExceptionHandler();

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
