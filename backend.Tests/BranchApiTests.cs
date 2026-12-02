
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using backend.Data;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace backend.Tests;

[Collection("Product Database Tests")]
public sealed class BranchApiTests :
    IClassFixture<CustomWebApplicationFactory>,
    IAsyncLifetime
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private const string TestJwtIssuer =
        "InventoryManagementSystem.Tests";

    private const string TestJwtAudience =
        "InventoryManagementSystem.Tests.Client";

    private const string TestJwtSigningKey =
        "InventoryTestJwtSigningKey32Byte";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    // Track only branches created by this test class.
    private readonly HashSet<string> _createdBranchCodes =
        new(StringComparer.OrdinalIgnoreCase);

    public BranchApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        SetBearerToken("ADMIN");
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_createdBranchCodes.Count == 0)
        {
            return;
        }

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        // Never delete unless the actual database is validated.
        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        await db.Branches
            .Where(b => _createdBranchCodes.Contains(b.Code))
            .ExecuteDeleteAsync();

        _createdBranchCodes.Clear();
    }

    // =========================================================
    // JWT HELPERS
    // =========================================================

    private void SetBearerToken(string role)
    {
        var token = CreateJwtToken(role);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    private void RemoveBearerToken()
    {
        _client.DefaultRequestHeaders.Authorization = null;
    }

    private static string CreateJwtToken(string role)
    {
        var now = DateTime.UtcNow;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "123"),
            new(ClaimTypes.NameIdentifier, "123"),
            new(ClaimTypes.Name, "Branch Integration Test User"),
            new(ClaimTypes.Email, "branch-test@example.com"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(TestJwtSigningKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestJwtIssuer,
            audience: TestJwtAudience,
            claims: claims,
            notBefore: now.AddMinutes(-1),
            expires: now.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // =========================================================
    // TEST DATA HELPER
    // =========================================================

    private async Task<JsonElement> CreateBranchAsync()
    {
        var code = $"TST-{Guid.NewGuid():N}"[..16];

        _createdBranchCodes.Add(code);

        var request = new
        {
            code,
            name = "Integration Test Branch",
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/branches",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body;
    }

    // =========================================================
    // GET TESTS
    // =========================================================

    [Fact]
    public async Task GetAll_AuthenticatedUser_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/branches");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ExistingBranch_ReturnsOk()
    {
        var created = await CreateBranchAsync();

        var id = created.GetProperty("id").GetInt32();

        var response = await _client.GetAsync(
            $"/api/branches/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            id,
            body.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task GetById_NonExistingBranch_ReturnsNotFound()
    {
        var response = await _client.GetAsync(
            "/api/branches/2147483000");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // =========================================================
    // CREATE TESTS
    // =========================================================

    [Fact]
    public async Task Create_ValidData_ReturnsCreatedAndNormalizesCode()
    {
        var code = $"br-{Guid.NewGuid():N}"[..16];

        _createdBranchCodes.Add(code.ToUpperInvariant());

        var request = new
        {
            code,
            name = "New Integration Branch",
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/branches",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            code.ToUpperInvariant(),
            body.GetProperty("code").GetString());

        Assert.True(
            body.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Create_DuplicateCode_ReturnsConflict()
    {
        var created = await CreateBranchAsync();

        var code = created.GetProperty("code").GetString();

        var request = new
        {
            code,
            name = "Duplicate Branch",
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/branches",
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidData_ReturnsBadRequest()
    {
        var request = new
        {
            code = "",
            name = "",
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/branches",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // =========================================================
    // UPDATE TESTS
    // =========================================================

    [Fact]
    public async Task Update_ExistingBranch_ReturnsOk()
    {
        var created = await CreateBranchAsync();

        var id = created.GetProperty("id").GetInt32();

        var request = new
        {
            code = $"UPD-{Guid.NewGuid():N}"[..16],
            name = "Updated Integration Branch",
            address = "Updated Address"
        };

        _createdBranchCodes.Add(request.code);

        var response = await _client.PutAsJsonAsync(
            $"/api/branches/{id}",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            request.name,
            body.GetProperty("name").GetString());

        Assert.Equal(
            request.code.ToUpperInvariant(),
            body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Update_NonExistingBranch_ReturnsNotFound()
    {
        var request = new
        {
            code = "UPDATE-TEST",
            name = "Updated Branch",
            address = "Phnom Penh"
        };

        var response = await _client.PutAsJsonAsync(
            "/api/branches/2147483000",
            request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_DuplicateCode_ReturnsConflict()
    {
        var first = await CreateBranchAsync();
        var second = await CreateBranchAsync();

        var firstCode = first.GetProperty("code").GetString();
        var secondId = second.GetProperty("id").GetInt32();

        var request = new
        {
            code = firstCode,
            name = "Updated Branch",
            address = "Phnom Penh"
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/branches/{secondId}",
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    // =========================================================
    // DEACTIVATE TESTS
    // =========================================================

    [Fact]
    public async Task Deactivate_ActiveBranch_ReturnsNoContent()
    {
        var created = await CreateBranchAsync();

        var id = created.GetProperty("id").GetInt32();

        var response = await _client.PatchAsync(
            $"/api/branches/{id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var branch = await db.Branches
            .AsNoTracking()
            .SingleAsync(b => b.Id == id);

        Assert.False(branch.IsActive);
        Assert.NotNull(branch.UpdatedAtUtc);
    }

    [Fact]
    public async Task Deactivate_AlreadyInactiveBranch_ReturnsNoContent()
    {
        var created = await CreateBranchAsync();

        var id = created.GetProperty("id").GetInt32();

        var firstResponse = await _client.PatchAsync(
            $"/api/branches/{id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        var secondResponse = await _client.PatchAsync(
            $"/api/branches/{id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            secondResponse.StatusCode);
    }

    [Fact]
    public async Task Deactivate_NonExistingBranch_ReturnsNotFound()
    {
        var response = await _client.PatchAsync(
            "/api/branches/2147483000/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // =========================================================
    // AUTHORIZATION TESTS
    // =========================================================

    [Fact]
    public async Task GetAll_StaffRole_ReturnsOk()
    {
        SetBearerToken("STAFF");

        var response = await _client.GetAsync("/api/branches");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_StaffRole_ReturnsForbidden()
    {
        SetBearerToken("STAFF");

        var request = new
        {
            code = $"STF-{Guid.NewGuid():N}"[..16],
            name = "Staff Created Branch",
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/branches",
            request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_StaffRole_ReturnsForbidden()
    {
        SetBearerToken("STAFF");

        var response = await _client.PutAsJsonAsync(
            "/api/branches/1",
            new
            {
                code = "STAFF-UPDATE",
                name = "Staff Update",
                address = "Phnom Penh"
            });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_StaffRole_ReturnsForbidden()
    {
        SetBearerToken("STAFF");

        var response = await _client.PatchAsync(
            "/api/branches/1/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AnonymousUser_ReturnsUnauthorized()
    {
        RemoveBearerToken();

        var response = await _client.GetAsync("/api/branches");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
