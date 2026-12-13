
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using backend.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace backend.Tests.Infrastructure;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureLogging(logging =>
        {
            logging.AddConsole();
            logging.SetMinimumLevel(LogLevel.Error);
        });

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                var testJwtKey = Convert.ToBase64String(
                    Encoding.UTF8.GetBytes(
                        "InventoryTestJwtSigningKey32Byte"));

                var testSettings = new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "InventoryManagementSystem.Tests",
                    ["Jwt:Audience"] = "InventoryManagementSystem.Tests.Client",
                    ["Jwt:Key"] = testJwtKey,
                    ["Jwt:ExpiresMinutes"] = "30"
                };

                configuration.AddInMemoryCollection(testSettings);
            });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            var connectionString =
                Environment.GetEnvironmentVariable(
                    "INVENTORY_TEST_CONNECTION_STRING");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Missing INVENTORY_TEST_CONNECTION_STRING environment variable.");
            }

            // Validate BEFORE registering the test database.
            TestDatabaseSafety.Validate(connectionString);

            services.AddDbContext<AppDbContext>(
                options => options.UseNpgsql(connectionString));

            services.AddHostedService<ApplyTestDatabaseMigrations>();
        });
    }
}

internal sealed class ApplyTestDatabaseMigrations : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ApplyTestDatabaseMigrations(
        IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task StartAsync(
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        // Validate the actual configured EF Core connection string.
        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        // Migration is allowed only after validation succeeds.
        await db.Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;
}
