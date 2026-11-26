
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Data;
using backend.Models;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace backend.Tests;

[Collection("Product Database Tests")]
public class AuthApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public AuthApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ValidData_ReturnsCreatedAndSavesUser()
    {
        // Arrange
        string email = $"test-{Guid.NewGuid():N}@example.com";
        string password = "SecurePass123";

        var request = new
        {
            fullName = "Integration Test User",
            email,
            password
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        // Assert HTTP response
        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.True(
            body.GetProperty("id").GetInt32() > 0);

        Assert.Equal(
            "Integration Test User",
            body.GetProperty("fullName").GetString());

        Assert.Equal(
            email,
            body.GetProperty("email").GetString());

        Assert.Equal(
            UserRoles.STAFF,
            body.GetProperty("role").GetString());

        Assert.True(
            body.GetProperty("isActive").GetBoolean());

        Assert.False(
            body.TryGetProperty("passwordHash", out _));

        // Assert database persistence
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var databaseName =
            db.Database.GetDbConnection().Database;

        Assert.Equal(TestDatabaseName, databaseName);

        var savedUser = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Email == email);

        Assert.NotNull(savedUser);

        Assert.Equal(
            "Integration Test User",
            savedUser.FullName);

        Assert.Equal(
            UserRoles.STAFF,
            savedUser.Role);

        Assert.True(savedUser.IsActive);

        Assert.NotEqual(
            password,
            savedUser.PasswordHash);

        Assert.NotNull(savedUser.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        // Arrange
        string email = $"duplicate-{Guid.NewGuid():N}@example.com";

        var firstRequest = new
        {
            fullName = "First User",
            email,
            password = "SecurePass123"
        };

        var secondRequest = new
        {
            fullName = "Second User",
            email = email.ToUpperInvariant(),
            password = "AnotherPass123"
        };

        // Act
        var firstResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            firstRequest);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            secondRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.Created,
            firstResponse.StatusCode);

        string errorBody =
    await secondResponse.Content.ReadAsStringAsync();

        Assert.True(
            secondResponse.StatusCode == HttpStatusCode.Conflict,
            $"Expected: {HttpStatusCode.Conflict}, " +
            $"Actual: {secondResponse.StatusCode}. " +
            $"Response Body: {errorBody}");
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("invalid@")]
    [InlineData("@example.com")]
    public async Task Register_InvalidEmail_ReturnsBadRequest(
        string email)
    {
        // Arrange
        var request = new
        {
            fullName = "Invalid Email User",
            email,
            password = "SecurePass123"
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("        ")]
    public async Task Register_InvalidPassword_ReturnsBadRequest(
        string password)
    {
        // Arrange
        var request = new
        {
            fullName = "Invalid Password User",
            email = $"password-{Guid.NewGuid():N}@example.com",
            password
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_MissingFullName_ReturnsBadRequest()
    {
        // Arrange
        var request = new
        {
            email = $"missing-name-{Guid.NewGuid():N}@example.com",
            password = "SecurePass123"
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_ClientRequestsAdminRole_AlwaysCreatesStaff()
    {
        // Arrange
        string email = $"role-test-{Guid.NewGuid():N}@example.com";

        var request = new
        {
            fullName = "Role Security Test",
            email,
            password = "SecurePass123",
            role = "ADMIN"
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            UserRoles.STAFF,
            body.GetProperty("role").GetString());

        // Verify PostgreSQL persistence
        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var databaseName =
            db.Database.GetDbConnection().Database;

        Assert.Equal(TestDatabaseName, databaseName);

        var savedUser = await db.Users
            .AsNoTracking()
            .SingleAsync(u => u.Email == email);

        Assert.Equal(UserRoles.STAFF, savedUser.Role);
    }



}
