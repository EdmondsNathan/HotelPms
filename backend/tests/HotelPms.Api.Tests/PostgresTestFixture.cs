using HotelPms.Persistence.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HotelPms.Api.Tests;

[CollectionDefinition("PostgreSQL integration tests")]
public class PostgresTestCollection : ICollectionFixture<PostgresTestFixture>
{
}

public class PostgresTestFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string DatabaseName = "hotel_pms_test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = configuration.Build();
            var connectionString =
                Environment.GetEnvironmentVariable("HOTEL_PMS_TEST_CONNECTION_STRING")
                ?? settings.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Configure the PostgreSQL test connection.");

            var connection = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Database = DatabaseName
            };

            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString
            });
        });
    }

    public async Task InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelPmsDbContext>();

        if (db.Database.GetDbConnection().Database != DatabaseName)
        {
            throw new InvalidOperationException($"Expected the {DatabaseName} database.");
        }

        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync(
            """
            DO $$
            DECLARE
                tables text;
            BEGIN
                SELECT string_agg(format('%I.%I', schemaname, tablename), ', ')
                INTO tables
                FROM pg_tables
                WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory';

                IF tables IS NOT NULL THEN
                    EXECUTE 'TRUNCATE TABLE ' || tables || ' RESTART IDENTITY';
                END IF;
            END $$;
            """);
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();
}
