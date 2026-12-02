
using System;
using backend.Tests.Infrastructure;
using Xunit;

namespace backend.Tests;

public class TestDatabaseSafetyTests
{
    [Fact]
    public void Validate_ValidConnectionString_DoesNotThrow()
    {
        const string connectionString =
            "Host=localhost;Port=5432;" +
            "Database=inventory_management_integration_test;";

        var exception = Record.Exception(
            () => TestDatabaseSafety.Validate(connectionString));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Host=localhost;Port=5433;Database=inventory_management_integration_test;")]
    [InlineData("Host=localhost;Port=5432;Database=production;")]
    [InlineData("Host=remote-server;Port=5432;Database=inventory_management_integration_test;")]
    public void Validate_InvalidConnectionString_Throws(
        string connectionString)
    {
        Assert.Throws<InvalidOperationException>(
            () => TestDatabaseSafety.Validate(connectionString));
    }

    [Fact]
    public void Validate_NullConnectionString_Throws()
    {
        Assert.Throws<InvalidOperationException>(
            () => TestDatabaseSafety.Validate(null));
    }
}
