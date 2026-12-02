
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using backend.Data;
using backend.Models;
using backend.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;
using System.Collections.Generic;


namespace backend.Tests;

[Collection("Product Database Tests")]
public class AuthApiTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private const string TestJwtIssuer =
        "InventoryManagementSystem.Tests";

    private const string TestJwtAudience =
        "InventoryManagementSystem.Tests.Client";

    private const string TestJwtKey =
        "InventoryTestJwtSigningKey32Byte";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private readonly HashSet<string> _createdTestEmails =
      new(StringComparer.OrdinalIgnoreCase);

    private void TrackTestUser(string email)
    {
        _createdTestEmails.Add(email);
    }
    public AuthApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_createdTestEmails.Count == 0)
        {
            return;
        }

        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Validate the test database before deleting test users.
        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        await db.Users
            .Where(u => _createdTestEmails.Contains(u.Email))
            .ExecuteDeleteAsync();

        _createdTestEmails.Clear();
    }

    [Fact]
    public async Task Register_ValidData_ReturnsCreatedAndSavesUser()
    {
        var request = new
        {
            fullName = "Test User",
            email = $"register-{Guid.NewGuid():N}@example.com",
            password = "SecurePass123"

        };
        TrackTestUser(request.email);


        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            request.email,
            body.GetProperty("email").GetString());

        Assert.Equal(
            request.fullName,
            body.GetProperty("fullName").GetString());

        Assert.False(body.TryGetProperty("password", out _));
        Assert.False(body.TryGetProperty("passwordHash", out _));

        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var savedUser = await db.Users.SingleOrDefaultAsync(
            u => u.Email == request.email);

        Assert.NotNull(savedUser);
        Assert.Equal(request.fullName, savedUser.FullName);
        Assert.Equal(UserRoles.STAFF, savedUser.Role);
        Assert.True(savedUser.IsActive);
        Assert.NotEqual(request.password, savedUser.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var email = $"duplicate-{Guid.NewGuid():N}@example.com";
        TrackTestUser(email);
   
        var request = new
        {
            fullName = "Duplicate User",
            email,
            password = "SecurePass123"
        };

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            firstResponse.StatusCode);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            secondResponse.StatusCode);
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("invalid@")]
    [InlineData("@example.com")]
    public async Task Register_InvalidEmail_ReturnsBadRequest(
        string email)
    {
        var request = new
        {
            fullName = "Invalid Email User",
            email,
            password = "SecurePass123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("ThisPasswordIsLongerThanOneHundredCharacters_ThisPasswordIsLongerThanOneHundredCharacters_12345678901234567890")]
    public async Task Register_InvalidPassword_ReturnsBadRequest(
        string password)
    {
        var request = new
        {
            fullName = "Invalid Password User",
            email = $"invalid-password-{Guid.NewGuid():N}@example.com",
            password
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_MissingFullName_ReturnsBadRequest()
    {
        var request = new
        {
            email = $"missing-name-{Guid.NewGuid():N}@example.com",
            password = "SecurePass123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_ClientRequestsAdminRole_AlwaysCreatesStaff()
    {
        var request = new
        {
            fullName = "Role Test User",
            email = $"role-test-{Guid.NewGuid():N}@example.com",
            password = "SecurePass123",
            role = UserRoles.ADMIN
        };
        TrackTestUser(request.email);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            UserRoles.STAFF,
            body.GetProperty("role").GetString());

        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedUser = await db.Users.SingleOrDefaultAsync(
            u => u.Email == request.email);

        Assert.NotNull(savedUser);
        Assert.Equal(UserRoles.STAFF, savedUser.Role);
    }



    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkAndValidJwtToken()
    {
        var email = $"login-{Guid.NewGuid():N}@example.com";
        TrackTestUser(email);
        var password = "SecurePass123";
     
        var registeredUserId = await RegisterTestUserAsync(
            email,
            password);

        var loginRequest = new
        {
            email,
            password
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        var accessToken = body
            .GetProperty("accessToken")
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        Assert.Equal(
            "Bearer",
            body.GetProperty("tokenType").GetString());

        var expiresAtUtc = body
            .GetProperty("expiresAtUtc")
            .GetDateTime();

        Assert.True(
            expiresAtUtc > DateTime.UtcNow,
            "JWT expiration must be in the future.");

        Assert.True(
            expiresAtUtc <= DateTime.UtcNow.AddMinutes(31),
            "JWT expiration must not exceed the configured 30-minute lifetime.");

        var returnedUser = body.GetProperty("user");

        Assert.Equal(
            email,
            returnedUser.GetProperty("email").GetString());

        Assert.Equal(
            registeredUserId,
            returnedUser.GetProperty("id").GetInt32());

        Assert.Equal(
            UserRoles.STAFF,
            returnedUser.GetProperty("role").GetString());

        // Validate JWT signature, issuer, audience and lifetime.
        var tokenHandler = new JwtSecurityTokenHandler();

        var testKey = Encoding.UTF8.GetBytes(TestJwtKey);

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = TestJwtIssuer,

            ValidateAudience = true,
            ValidAudience = TestJwtAudience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(testKey),

            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,

            ClockSkew = TimeSpan.Zero
        };

        var principal = tokenHandler.ValidateToken(
            accessToken!,
            validationParameters,
            out var validatedToken);

        Assert.IsType<JwtSecurityToken>(validatedToken);

        var jwtToken = (JwtSecurityToken)validatedToken;

        // Verify issuer and audience.
        Assert.Equal(TestJwtIssuer, jwtToken.Issuer);

        Assert.Contains(
            TestJwtAudience,
            jwtToken.Audiences);

        // Verify JWT claims.
        Assert.Equal(
            registeredUserId.ToString(),
            jwtToken.Claims.First(
                c => c.Type == JwtRegisteredClaimNames.Sub).Value);

        Assert.Equal(
            email,
            jwtToken.Claims.First(
                c => c.Type == JwtRegisteredClaimNames.Email).Value);

        Assert.Equal(
            UserRoles.STAFF,
            jwtToken.Claims.First(
                c => c.Type == ClaimTypes.Role).Value);

        Assert.False(
            string.IsNullOrWhiteSpace(
                jwtToken.Claims.First(
                    c => c.Type == JwtRegisteredClaimNames.Jti).Value));

        Assert.Equal(
            registeredUserId.ToString(),
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);

        Assert.Equal(
            UserRoles.STAFF,
            principal.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsUnauthorized()
    {
        var email = $"wrong-password-{Guid.NewGuid():N}@example.com";
        TrackTestUser(email);
        var password = "SecurePass123";

        await RegisterTestUserAsync(email, password);

        var loginRequest = new
        {
            email,
            password = "WrongPassword123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginRequest);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsUnauthorized()
    {
        var loginRequest = new
        {
            email = $"unknown-{Guid.NewGuid():N}@example.com",
            password = "SecurePass123"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginRequest);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_InactiveUser_ReturnsUnauthorized()
    {
        var email = $"inactive-{Guid.NewGuid():N}@example.com";
        TrackTestUser(email);
        var password = "SecurePass123";

        var userId = await RegisterTestUserAsync(email, password);

        // Deactivate the user directly in the test database.
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var user = await db.Users.SingleAsync(
                u => u.Id == userId);

            user.IsActive = false;

            await db.SaveChangesAsync();
        }

        var loginRequest = new
        {
            email,
            password
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginRequest);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_UpperCaseAndWhitespaceEmail_ReturnsOk()
    {
        var email = $"normalized-{Guid.NewGuid():N}@example.com";
        TrackTestUser(email);
        var password = "SecurePass123";

        await RegisterTestUserAsync(email, password);

        var loginRequest = new
        {
            email = $"  {email.ToUpperInvariant()}  ",
            password
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            loginRequest);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(
            string.IsNullOrWhiteSpace(
                body.GetProperty("accessToken").GetString()));

        Assert.Equal(
            email,
            body.GetProperty("user").GetProperty("email").GetString());
    }




    // ============================================================
    // AUTHENTICATION TESTS
    // ============================================================

    [Fact]
    public async Task Products_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Categories_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Products_InvalidJwt_ReturnsUnauthorized()
    {
        var response = await SendWithBearerTokenAsync(
            HttpMethod.Get,
            "/api/products",
            "this-is-not-a-valid-jwt");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Products_InvalidSignature_ReturnsUnauthorized()
    {
        var token = CreateJwtToken(
            UserRoles.STAFF,
            DateTime.UtcNow.AddMinutes(10),
            signingKey: "DifferentSigningKey32BytesLong!!");

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Get,
            "/api/products",
            token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Products_ExpiredJwt_ReturnsUnauthorized()
    {
        var token = CreateJwtToken(
            UserRoles.STAFF,
            DateTime.UtcNow.AddMinutes(-10));

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Get,
            "/api/products",
            token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Products_ValidStaffToken_ReturnsOk()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Get,
            "/api/products?page=1&pageSize=10",
            token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ============================================================
    // PRODUCT ROLE-BASED AUTHORIZATION TESTS
    // Permission matrix:
    // ADMIN: GET, POST, PUT, DELETE
    // MANAGER: GET, POST, PUT, DELETE
    // STAFF: GET, POST, PUT
    // ============================================================

    [Fact]
    public async Task Staff_DeleteProduct_ReturnsForbidden()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Delete,
            "/api/products/2147483647",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manager_DeleteProduct_IsAuthorized()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.MANAGER);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Delete,
            "/api/products/2147483647",
            token);

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CreateProduct_IsAuthorized()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var product = new
        {
            name = "Authorization Test Product",
            sku = $"AUTH-{Guid.NewGuid():N}",
            unitPrice = 12.50m,
            quantity = 10,
            categoryId = (int?)null
        };

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Post,
            "/api/products",
            token,
            product);

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Staff_UpdateProduct_IsAuthorized()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var product = new
        {
            name = "Authorization Update Product",
            sku = $"AUTH-UPDATE-{Guid.NewGuid():N}",
            unitPrice = 12.50m,
            quantity = 10,
            categoryId = (int?)null
        };

        var createResponse = await SendWithBearerTokenAsync(
            HttpMethod.Post,
            "/api/products",
            token,
            product);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdBody = await createResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var productId = createdBody.GetProperty("id").GetInt32();

        var updatedProduct = new
        {
            name = "Authorization Updated Product",
            sku = $"AUTH-UPDATED-{Guid.NewGuid():N}",
            unitPrice = 20.00m,
            quantity = 25,
            categoryId = (int?)null
        };

        var updateResponse = await SendWithBearerTokenAsync(
            HttpMethod.Put,
            $"/api/products/{productId}",
            token,
            updatedProduct);

        Assert.NotEqual(HttpStatusCode.Unauthorized, updateResponse.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
    }

    // ============================================================
    // CATEGORY ROLE-BASED AUTHORIZATION TESTS
    // Permission matrix:
    // ADMIN: GET, POST, PUT, DELETE
    // MANAGER: GET, POST, PUT
    // STAFF: GET only
    // ============================================================

    [Fact]
    public async Task Staff_CreateCategory_ReturnsForbidden()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Post,
            "/api/categories",
            token,
            new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_UpdateCategory_ReturnsForbidden()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Put,
            "/api/categories/2147483647",
            token,
            new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_DeleteCategory_ReturnsForbidden()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.STAFF);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Delete,
            "/api/categories/2147483647",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manager_DeleteCategory_ReturnsForbidden()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.MANAGER);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Delete,
            "/api/categories/2147483647",
            token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_DeleteCategory_IsAuthorized()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.ADMIN);

        var response = await SendWithBearerTokenAsync(
            HttpMethod.Delete,
            "/api/categories/2147483647",
            token);

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Manager_CreateCategory_PassesAuthorization()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.MANAGER);

        // An empty DTO body is intentional. The test checks that authorization
        // allows MANAGER through; model validation may then return BadRequest.
        var response = await SendWithBearerTokenAsync(
            HttpMethod.Post,
            "/api/categories",
            token,
            new { });

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manager_UpdateCategory_PassesAuthorization()
    {
        var token = await RegisterAndCreateTokenAsync(UserRoles.MANAGER);

        // An empty DTO body is intentional. The test checks authorization
        // independently from category validation and persistence.
        var response = await SendWithBearerTokenAsync(
            HttpMethod.Put,
            "/api/categories/2147483647",
            token,
            new { });

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ============================================================
    // AUTHORIZATION TEST HELPERS
    // ============================================================

    private async Task<string> RegisterAndCreateTokenAsync(string role)
    {
        var email = $"authorization-{Guid.NewGuid():N}@example.com";
        var password = "SecurePass123";

        var userId = await RegisterTestUserAsync(email, password);

        return CreateJwtToken(
            role,
            DateTime.UtcNow.AddMinutes(10),
            userId,
            email);
    }

    private static string CreateJwtToken(
        string role,
        DateTime expiresAtUtc,
        int userId = 123,
        string email = "authorization-test@example.com",
        string? signingKey = null)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "Authorization Test User"),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var keyBytes = Encoding.UTF8.GetBytes(signingKey ?? TestJwtKey);
        var securityKey = new SymmetricSecurityKey(keyBytes);

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256);

        var notBefore = expiresAtUtc <= DateTime.UtcNow
            ? expiresAtUtc.AddMinutes(-5)
            : DateTime.UtcNow.AddMinutes(-1);

        var token = new JwtSecurityToken(
            issuer: TestJwtIssuer,
            audience: TestJwtAudience,
            claims: claims,
            notBefore: notBefore,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<HttpResponseMessage> SendWithBearerTokenAsync(
        HttpMethod method,
        string requestUri,
        string token,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, requestUri);

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _client.SendAsync(request);
    }

    private async Task<int> RegisterTestUserAsync(
        string email,
        string password)
    {
        TrackTestUser(email);
        var request = new
        {
            fullName = "Integration Test User",
            email,
            password
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var user = await db.Users.SingleAsync(
            u => u.Email == email);

        return user.Id;
    }
}
