
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using backend.Data;
using backend.Models;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace backend.Tests;

[Collection("Product Database Tests")]
public sealed class WarehouseApiTests :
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

    // Track only warehouses created by this test class.
    private readonly HashSet<string> _createdWarehouseCodes =
        new(StringComparer.OrdinalIgnoreCase);

    public WarehouseApiTests(CustomWebApplicationFactory factory)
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
        if (_createdWarehouseCodes.Count == 0)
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

        // Find only warehouses created by this test class.
        var warehouseIds = await db.Warehouses
            .Where(w => _createdWarehouseCodes.Contains(w.Code))
            .Select(w => w.Id)
            .ToListAsync();

        if (warehouseIds.Count > 0)
        {
            // Remove dependent locations first.
            await db.WarehouseLocations
                .Where(l => warehouseIds.Contains(l.WarehouseId))
                .ExecuteDeleteAsync();

            // Then remove only our test warehouses.
            await db.Warehouses
                .Where(w => _createdWarehouseCodes.Contains(w.Code))
                .ExecuteDeleteAsync();
        }

        _createdWarehouseCodes.Clear();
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
            new(ClaimTypes.Name, "Warehouse Integration Test User"),
            new(ClaimTypes.Email, "warehouse-test@example.com"),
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
    // TEST DATA HELPERS
    // =========================================================

    private static string NewWarehouseCode(string prefix = "TST")
    {
        return $"{prefix}-{Guid.NewGuid():N}"[..20];
    }

    private async Task<JsonElement> CreateWarehouseAsync()
    {
        var code = NewWarehouseCode();

        _createdWarehouseCodes.Add(code);

        var request = new
        {
            code,
            name = "Integration Test Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body;
    }

    private async Task CreateActiveLocationAsync(int warehouseId)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var location = new WarehouseLocation
        {
            WarehouseId = warehouseId,
            Code = $"LOC-{Guid.NewGuid():N}"[..16],
            Name = "Integration Test Location",
            LocationType = WarehouseLocationTypes.SELLABLE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.WarehouseLocations.Add(location);

        await db.SaveChangesAsync();
    }

    // =========================================================
    // GET TESTS
    // =========================================================

    [Fact]
    public async Task GetAll_AuthenticatedUser_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/warehouses");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_StaffRole_ReturnsOk()
    {
        SetBearerToken("STAFF");

        var response = await _client.GetAsync("/api/warehouses");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task GetById_ExistingWarehouse_ReturnsOk()
    {
        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        var response = await _client.GetAsync(
            $"/api/warehouses/{id}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            id,
            body.GetProperty("id").GetInt32());

        Assert.Equal(
            created.GetProperty("code").GetString(),
            body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetById_NonExistingWarehouse_ReturnsNotFound()
    {
        var response = await _client.GetAsync(
            "/api/warehouses/2147483000");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // =========================================================
    // CREATE TESTS
    // =========================================================

    [Fact]
    public async Task Create_ValidData_ReturnsCreated()
    {
        var code = NewWarehouseCode("CRT");

        _createdWarehouseCodes.Add(code);

        var request = new
        {
            code,
            name = "New Integration Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            code.ToUpperInvariant(),
            body.GetProperty("code").GetString());

        Assert.Equal(
            "New Integration Warehouse",
            body.GetProperty("name").GetString());

        Assert.Equal(
            WarehouseTypes.CENTRAL,
            body.GetProperty("warehouseType").GetString());

        Assert.True(
            body.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Create_DuplicateCode_ReturnsConflict()
    {
        var created = await CreateWarehouseAsync();

        var code = created.GetProperty("code").GetString();

        var request = new
        {
            code,
            name = "Duplicate Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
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
            warehouseType = "",
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // =========================================================
    // UPDATE TESTS
    // =========================================================

    [Fact]
    public async Task Update_ExistingWarehouse_ReturnsOk()
    {
        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        var updatedCode = NewWarehouseCode("UPD");

        _createdWarehouseCodes.Add(updatedCode);

        var request = new
        {
            code = updatedCode,
            name = "Updated Integration Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Updated Address"
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/warehouses/{id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            updatedCode.ToUpperInvariant(),
            body.GetProperty("code").GetString());

        Assert.Equal(
            request.name,
            body.GetProperty("name").GetString());

        Assert.Equal(
            request.address,
            body.GetProperty("address").GetString());
    }

    [Fact]
    public async Task Update_NonExistingWarehouse_ReturnsNotFound()
    {
        var request = new
        {
            code = NewWarehouseCode("UPD"),
            name = "Updated Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PutAsJsonAsync(
            "/api/warehouses/2147483000",
            request);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_DuplicateCode_ReturnsConflict()
    {
        var first = await CreateWarehouseAsync();
        var second = await CreateWarehouseAsync();

        var firstCode = first.GetProperty("code").GetString();
        var secondId = second.GetProperty("id").GetInt32();

        var request = new
        {
            code = firstCode,
            name = "Updated Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/warehouses/{secondId}",
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    // =========================================================
    // DEACTIVATE TESTS
    // =========================================================

    [Fact]
    public async Task Deactivate_ActiveWarehouse_ReturnsNoContent()
    {
        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        var response = await _client.PatchAsync(
            $"/api/warehouses/{id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var warehouse = await db.Warehouses
            .AsNoTracking()
            .SingleAsync(w => w.Id == id);

        Assert.False(warehouse.IsActive);
        Assert.NotNull(warehouse.UpdatedAtUtc);
    }

    [Fact]
    public async Task Deactivate_NonExistingWarehouse_ReturnsNotFound()
    {
        var response = await _client.PatchAsync(
            "/api/warehouses/2147483000/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_WarehouseWithActiveLocation_ReturnsConflict()
    {
        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        // Create a real active location in the integration database.
        await CreateActiveLocationAsync(id);

        var response = await _client.PatchAsync(
            $"/api/warehouses/{id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        // Verify that the warehouse remains active.
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var warehouse = await db.Warehouses
            .AsNoTracking()
            .SingleAsync(w => w.Id == id);

        Assert.True(warehouse.IsActive);
    }

    // =========================================================
    // AUTHORIZATION TESTS
    // =========================================================

    [Fact]
    public async Task Create_StaffRole_ReturnsForbidden()
    {
        SetBearerToken("STAFF");

        var request = new
        {
            code = NewWarehouseCode("STF"),
            name = "Staff Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
            request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_StaffRole_ReturnsForbidden()
    {
        // Arrange: Create a warehouse first using ADMIN.
        var warehouse = await CreateWarehouseAsync();
        var warehouseId = warehouse.GetProperty("id").GetInt32();

        // Switch to STAFF.
        SetBearerToken(CreateJwtToken("STAFF"));

        var request = new
        {
            Code = NewWarehouseCode(),
            Name = "Updated Warehouse",
            WarehouseType = "CENTRAL",
            OwnerBranchId = (int?)null,
            Address = "Test Address"
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/warehouses/{warehouseId}",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_StaffRole_ReturnsForbidden()
    {
        // Arrange: Create a warehouse first using ADMIN.
        var warehouse = await CreateWarehouseAsync();
        var warehouseId = warehouse.GetProperty("id").GetInt32();

        // Switch to STAFF.
        SetBearerToken(CreateJwtToken("STAFF"));

        // Act
        var response = await _client.PatchAsync(
            $"/api/warehouses/{warehouseId}/deactivate",
            content: null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // =========================================================
    // MANAGER AUTHORIZATION TESTS
    // =========================================================

    [Fact]
    public async Task Create_ManagerRole_ReturnsCreated()
    {
        SetBearerToken("MANAGER");

        var code = NewWarehouseCode("MGR");

        _createdWarehouseCodes.Add(code);

        var request = new
        {
            code,
            name = "Manager Created Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_ManagerRole_ReturnsOk()
    {
        SetBearerToken("ADMIN");

        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        SetBearerToken("MANAGER");

        var request = new
        {
            code = NewWarehouseCode("MGR"),
            name = "Manager Updated Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        _createdWarehouseCodes.Add(request.code);

        var response = await _client.PutAsJsonAsync(
            $"/api/warehouses/{id}",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_ManagerRole_ReturnsNoContent()
    {
        SetBearerToken("ADMIN");

        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        SetBearerToken("MANAGER");

        var response = await _client.PatchAsync(
            $"/api/warehouses/{id}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }

    // =========================================================
    // ANONYMOUS AUTHENTICATION TESTS
    // =========================================================

    [Fact]
    public async Task GetAll_AnonymousUser_ReturnsUnauthorized()
    {
        RemoveBearerToken();

        var response = await _client.GetAsync(
            "/api/warehouses");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetById_AnonymousUser_ReturnsUnauthorized()
    {
        RemoveBearerToken();

        var response = await _client.GetAsync(
            "/api/warehouses/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
    [Fact]
    public async Task Create_AnonymousUser_ReturnsUnauthorized()
    {
        // Arrange
        RemoveBearerToken();

        var code = NewWarehouseCode("ANON");

        var request = new
        {
            code,
            name = "Anonymous Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/warehouses",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
    [Fact]
    public async Task Update_AnonymousUser_ReturnsUnauthorized()
    {
        // Arrange
        SetBearerToken("ADMIN");

        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        RemoveBearerToken();

        var request = new
        {
            code = NewWarehouseCode("ANON"),
            name = "Anonymous Updated Warehouse",
            warehouseType = WarehouseTypes.CENTRAL,
            ownerBranchId = (int?)null,
            address = "Phnom Penh"
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/warehouses/{id}",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
    [Fact]
    public async Task Deactivate_AnonymousUser_ReturnsUnauthorized()
    {
        // Arrange
        SetBearerToken("ADMIN");

        var created = await CreateWarehouseAsync();

        var id = created.GetProperty("id").GetInt32();

        RemoveBearerToken();

        // Act
        var response = await _client.PatchAsync(
            $"/api/warehouses/{id}/deactivate",
            content: null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

}
