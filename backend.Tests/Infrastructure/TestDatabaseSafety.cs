
using System;
using Npgsql;

namespace backend.Tests.Infrastructure;

internal static class TestDatabaseSafety
{
    private const string ExpectedHost = "localhost";
    private const int ExpectedPort = 5432;

    private const string ExpectedDatabase =
        "inventory_management_integration_test";

    public static void Validate(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Database safety check failed: connection string is missing.");
        }

        NpgsqlConnectionStringBuilder builder;

        try
        {
            builder = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                "Database safety check failed: invalid connection string.",
                ex);
        }

        bool validHost = string.Equals(
            builder.Host,
            ExpectedHost,
            StringComparison.OrdinalIgnoreCase);

        bool validPort = builder.Port == ExpectedPort;

        bool validDatabase = string.Equals(
            builder.Database,
            ExpectedDatabase,
            StringComparison.Ordinal);

        if (!validHost || !validPort || !validDatabase)
        {
            throw new InvalidOperationException(
                "Refusing database operation. Expected " +
                $"Host={ExpectedHost}, " +
                $"Port={ExpectedPort}, " +
                $"Database={ExpectedDatabase}. " +
                "The configured connection does not match the test database.");
        }
    }
}
