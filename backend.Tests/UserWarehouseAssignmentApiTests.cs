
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

namespace backend.Tests;

[Collection("Product Database Tests")]
public sealed class UserWarehouseAssignmentApiTests :
    IClassFixture<CustomWebApplicationFactory>,
    IAsyncLifetime
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private const string TestJwtIssuer =
        "InventoryManagementSystem.Tests";

    private const string TestJwtAudience =
        "InventoryManagementSystem.Tests.Client";

    private const string TestJwtKey =
        "InventoryTestJwtSigningKey32Byte";

    private const string BaseUrl =
        "/api/user-warehouse-assignments";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private readonly HashSet<string> _createdEmails =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<int> _createdUserIds = [];

    private readonly HashSet<int> _createdBranchIds = [];

    private readonly HashSet<int> _createdWarehouseIds = [];

    public UserWarehouseAssignmentApiTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync()
        => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_createdEmails.Count == 0 &&
            _createdBranchIds.Count == 0 &&
            _createdWarehouseIds.Count == 0)
        {
            return;
        }

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        // 1. Delete UserWarehouseAssignments first.
        await db.UserWarehouseAssignments
            .Where(a =>
                _createdUserIds.Contains(a.UserId) ||
                _createdUserIds.Contains(a.AssignedByUserId) ||
                (a.DeactivatedByUserId.HasValue &&
                 _createdUserIds.Contains(a.DeactivatedByUserId.Value)) ||
                _createdWarehouseIds.Contains(a.WarehouseId))
            .ExecuteDeleteAsync();

        // 2. Delete UserBranchAssignments.
        await db.UserBranchAssignments
            .Where(a =>
                _createdUserIds.Contains(a.UserId) ||
                _createdUserIds.Contains(a.AssignedByUserId) ||
                (a.DeactivatedByUserId.HasValue &&
                 _createdUserIds.Contains(a.DeactivatedByUserId.Value)) ||
                _createdBranchIds.Contains(a.BranchId))
            .ExecuteDeleteAsync();

        // 3. Delete WarehouseBranchAssignments.
        await db.WarehouseBranchAssignments
            .Where(a =>
                _createdWarehouseIds.Contains(a.WarehouseId) ||
                _createdBranchIds.Contains(a.BranchId))
            .ExecuteDeleteAsync();

        // 4. Delete Warehouses.
        if (_createdWarehouseIds.Count > 0)
        {
            await db.Warehouses
                .Where(w => _createdWarehouseIds.Contains(w.Id))
                .ExecuteDeleteAsync();
        }

        // 5. Delete Branches.
        if (_createdBranchIds.Count > 0)
        {
            await db.Branches
                .Where(b => _createdBranchIds.Contains(b.Id))
                .ExecuteDeleteAsync();
        }

        // 6. Delete Users last.
        if (_createdUserIds.Count > 0)
        {
            await db.Users
                .Where(u => _createdUserIds.Contains(u.Id))
                .ExecuteDeleteAsync();
        }

        _createdEmails.Clear();
        _createdUserIds.Clear();
        _createdBranchIds.Clear();
        _createdWarehouseIds.Clear();
    }

    // =========================================================
    // TEST DATA HELPERS
    // =========================================================

    private async Task<int> CreateUserAsync()
    {
        var email =
            $"uwa-{Guid.NewGuid():N}@example.com";

        _createdEmails.Add(email);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                fullName = "User Warehouse Assignment Test",
                email,
                password = "SecurePass123"
            });

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var user = await db.Users
            .SingleAsync(u => u.Email == email);

        _createdUserIds.Add(user.Id);

        return user.Id;
    }

    private async Task<int> CreateBranchAsync(
        bool isActive = true)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var branch = new Branch
        {
            Code =
                $"UWA-{Guid.NewGuid():N}"[..16]
                    .ToUpperInvariant(),

            Name = "User Warehouse Assignment Test Branch",
            Address = "Integration Test",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Branches.Add(branch);

        await db.SaveChangesAsync();

        _createdBranchIds.Add(branch.Id);

        return branch.Id;
    }

    private async Task<int> CreateWarehouseAsync(
        int? ownerBranchId = null,
        string warehouseType = WarehouseTypes.CENTRAL,
        bool isActive = true)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var warehouse = new Warehouse
        {
            Code =
                $"UWA-{Guid.NewGuid():N}"[..16]
                    .ToUpperInvariant(),

            Name = "User Warehouse Assignment Test Warehouse",
            WarehouseType = warehouseType,
            OwnerBranchId = ownerBranchId,
            Address = "Integration Test",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Warehouses.Add(warehouse);

        await db.SaveChangesAsync();

        _createdWarehouseIds.Add(warehouse.Id);

        return warehouse.Id;
    }

    private async Task SetUserActiveAsync(
        int userId,
        bool isActive)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        var user = await db.Users
            .SingleAsync(u => u.Id == userId);

        user.IsActive = isActive;

        await db.SaveChangesAsync();
    }

    private async Task SetBranchActiveAsync(
        int branchId,
        bool isActive)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        var branch = await db.Branches
            .SingleAsync(b => b.Id == branchId);

        branch.IsActive = isActive;

        await db.SaveChangesAsync();
    }

    private async Task SetWarehouseActiveAsync(
        int warehouseId,
        bool isActive)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        var warehouse = await db.Warehouses
            .SingleAsync(w => w.Id == warehouseId);

        warehouse.IsActive = isActive;

        await db.SaveChangesAsync();
    }

    // =========================================================
    // JWT HELPERS
    // =========================================================

    private async Task<string> CreateTokenAsync(
        string role = UserRoles.ADMIN)
    {
        var userId = await CreateUserAsync();

        return CreateJwtToken(userId, role);
    }

    private static string CreateJwtToken(
        int userId,
        string role)
    {
        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                userId.ToString()),

            new Claim(
                JwtRegisteredClaimNames.Email,
                $"uwa-{userId}@example.com"),

            new Claim(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(
                ClaimTypes.Name,
                "User Warehouse Assignment Test"),

            new Claim(
                ClaimTypes.Role,
                role),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(TestJwtKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: TestJwtIssuer,
            audience: TestJwtAudience,
            claims: claims,
            notBefore: now.AddMinutes(-1),
            expires: now.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    private static int GetUserIdFromToken(string token)
    {
        var jwt = new JwtSecurityTokenHandler()
            .ReadJwtToken(token);

        var value = jwt.Claims.First(
            c => c.Type == ClaimTypes.NameIdentifier).Value;

        return int.Parse(value);
    }

    // =========================================================
    // HTTP HELPERS
    // =========================================================

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token = null,
        object? body = null)
    {
        using var request =
            new HttpRequestMessage(method, url);

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _client.SendAsync(request);
    }

    private static object CreateRequest(
        int userId,
        int warehouseId)
    {
        return new
        {
            userId,
            warehouseId
        };
    }

    private async Task CreateUserBranchAssignmentAsync(
        string token,
        int userId,
        int branchId)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            new
            {
                userId,
                branchId
            });

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    private async Task CreateWarehouseBranchAssignmentAsync(
        string token,
        int warehouseId,
        int branchId)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/warehouse-branch-assignments",
            token,
            new
            {
                warehouseId,
                branchId
            });

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    private async Task<int> CreateAssignmentAsync(
        string token,
        int userId,
        int warehouseId)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(userId, warehouseId));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("id").GetInt32();
    }

    private async Task<(int UserId, int BranchId, int WarehouseId)>
        CreateCommonBranchSetupAsync(string token)
    {
        var userId = await CreateUserAsync();

        var branchId = await CreateBranchAsync();

        var warehouseId = await CreateWarehouseAsync();

        await CreateUserBranchAssignmentAsync(
            token,
            userId,
            branchId);

        await CreateWarehouseBranchAssignmentAsync(
            token,
            warehouseId,
            branchId);

        return (userId, branchId, warehouseId);
    }

    private async Task<JsonElement> GetAssignmentFromDatabaseAsync(
        int assignmentId)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        var assignment = await db.UserWarehouseAssignments
            .AsNoTracking()
            .SingleAsync(a => a.Id == assignmentId);

        return JsonSerializer.SerializeToElement(new
        {
            id = assignment.Id,
            userId = assignment.UserId,
            warehouseId = assignment.WarehouseId,
            isActive = assignment.IsActive,
            createdAtUtc = assignment.CreatedAtUtc,
            assignedByUserId = assignment.AssignedByUserId,
            deactivatedAtUtc = assignment.DeactivatedAtUtc,
            deactivatedByUserId = assignment.DeactivatedByUserId
        });
    }

    // =========================================================
    // AUTHENTICATION TESTS
    // =========================================================

    [Fact]
    public async Task GetAll_Anonymous_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetById_Anonymous_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            body: CreateRequest(1, 1));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_Anonymous_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/1/deactivate");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // =========================================================
    // AUTHORIZATION TESTS
    // =========================================================

    [Theory]
    [InlineData(UserRoles.STAFF)]
    [InlineData(UserRoles.MANAGER)]
    public async Task GetAll_NonAdmin_ReturnsForbidden(
        string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl,
            token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(UserRoles.STAFF)]
    [InlineData(UserRoles.MANAGER)]
    public async Task GetById_NonAdmin_ReturnsForbidden(
        string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/1",
            token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(UserRoles.STAFF)]
    [InlineData(UserRoles.MANAGER)]
    public async Task Create_NonAdmin_ReturnsForbidden(
        string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(1, 1));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(UserRoles.STAFF)]
    [InlineData(UserRoles.MANAGER)]
    public async Task Deactivate_NonAdmin_ReturnsForbidden(
        string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/1/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // =========================================================
    // GET TESTS
    // =========================================================

    [Fact]
    public async Task GetAll_Admin_ReturnsOkAndContainsAssignment()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        var assignmentId = await CreateAssignmentAsync(
            token,
            setup.UserId,
            setup.WarehouseId);

        var response = await SendAsync(
            HttpMethod.Get,
            BaseUrl,
            token);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            JsonValueKind.Array,
            body.ValueKind);

        Assert.Contains(
            body.EnumerateArray(),
            item => item.GetProperty("id").GetInt32() == assignmentId);
    }

    [Fact]
    public async Task GetById_ExistingAssignment_ReturnsOk()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        var assignmentId = await CreateAssignmentAsync(
            token,
            setup.UserId,
            setup.WarehouseId);

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/{assignmentId}",
            token);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            assignmentId,
            body.GetProperty("id").GetInt32());

        Assert.Equal(
            setup.UserId,
            body.GetProperty("userId").GetInt32());

        Assert.Equal(
            setup.WarehouseId,
            body.GetProperty("warehouseId").GetInt32());

        Assert.True(
            body.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task GetById_UnknownAssignment_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var response = await SendAsync(
            HttpMethod.Get,
            $"{BaseUrl}/2147483000",
            token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // =========================================================
    // CREATE VALIDATION TESTS
    // =========================================================

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public async Task Create_InvalidIds_ReturnsBadRequest(
        int userId,
        int warehouseId)
    {
        var token = await CreateTokenAsync();

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(userId, warehouseId));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownUser_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var warehouseId = await CreateWarehouseAsync();

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(2147483000, warehouseId));

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownWarehouse_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();

        var branchId = await CreateBranchAsync();

        await CreateUserBranchAssignmentAsync(
            token,
            userId,
            branchId);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(userId, 2147483000));

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_InactiveUser_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        await SetUserActiveAsync(
            setup.UserId,
            false);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(
                setup.UserId,
                setup.WarehouseId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_InactiveWarehouse_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        await SetWarehouseActiveAsync(
            setup.WarehouseId,
            false);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(
                setup.UserId,
                setup.WarehouseId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    // =========================================================
    // COMMON ACTIVE BRANCH TESTS
    // =========================================================

    [Fact]
    public async Task Create_UserAndWarehouseHaveNoCommonBranch_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();

        var userBranchId = await CreateBranchAsync();

        var warehouseBranchId = await CreateBranchAsync();

        var warehouseId = await CreateWarehouseAsync();

        await CreateUserBranchAssignmentAsync(
            token,
            userId,
            userBranchId);

        await CreateWarehouseBranchAssignmentAsync(
            token,
            warehouseId,
            warehouseBranchId);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(userId, warehouseId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_InactiveCommonBranch_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        // Both relationship records still exist and are active.
        // But the Branch itself is now inactive.
        await SetBranchActiveAsync(
            setup.BranchId,
            false);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(
                setup.UserId,
                setup.WarehouseId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    // =========================================================
    // CREATE SUCCESS / DUPLICATE TESTS
    // =========================================================

    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedAndPersistsAudit()
    {
        var token = await CreateTokenAsync();

        var actorId = GetUserIdFromToken(token);

        var setup =
            await CreateCommonBranchSetupAsync(token);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(
                setup.UserId,
                setup.WarehouseId));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var assignmentId =
            body.GetProperty("id").GetInt32();

        var saved = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        Assert.Equal(
            setup.UserId,
            saved.GetProperty("userId").GetInt32());

        Assert.Equal(
            setup.WarehouseId,
            saved.GetProperty("warehouseId").GetInt32());

        Assert.Equal(
            actorId,
            saved.GetProperty("assignedByUserId").GetInt32());

        Assert.True(
            saved.GetProperty("isActive").GetBoolean());

        Assert.NotEqual(
            JsonValueKind.Null,
            saved.GetProperty("createdAtUtc").ValueKind);

        Assert.Equal(
            JsonValueKind.Null,
            saved.GetProperty("deactivatedAtUtc").ValueKind);

        Assert.Equal(
            JsonValueKind.Null,
            saved.GetProperty("deactivatedByUserId").ValueKind);
    }

    [Fact]
    public async Task Create_DuplicateActiveAssignment_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        await CreateAssignmentAsync(
            token,
            setup.UserId,
            setup.WarehouseId);

        var response = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(
                setup.UserId,
                setup.WarehouseId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    // =========================================================
    // DEACTIVATE TESTS
    // =========================================================

    [Fact]
    public async Task Deactivate_ActiveAssignment_ReturnsNoContentAndSavesAudit()
    {
        var token = await CreateTokenAsync();

        var actorId = GetUserIdFromToken(token);

        var setup =
            await CreateCommonBranchSetupAsync(token);

        var assignmentId = await CreateAssignmentAsync(
            token,
            setup.UserId,
            setup.WarehouseId);

        var response = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/{assignmentId}/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var saved = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        Assert.False(
            saved.GetProperty("isActive").GetBoolean());

        Assert.Equal(
            actorId,
            saved.GetProperty("deactivatedByUserId").GetInt32());

        Assert.NotEqual(
            JsonValueKind.Null,
            saved.GetProperty("deactivatedAtUtc").ValueKind);
    }

    [Fact]
    public async Task Deactivate_AlreadyInactive_PreservesOriginalAudit()
    {
        var firstToken = await CreateTokenAsync();

        var secondToken = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(firstToken);

        var assignmentId = await CreateAssignmentAsync(
            firstToken,
            setup.UserId,
            setup.WarehouseId);

        var firstResponse = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/{assignmentId}/deactivate",
            firstToken);

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        var before = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        var secondResponse = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/{assignmentId}/deactivate",
            secondToken);

        Assert.Equal(
            HttpStatusCode.NoContent,
            secondResponse.StatusCode);

        var after = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        Assert.False(
            after.GetProperty("isActive").GetBoolean());

        Assert.Equal(
            before.GetProperty("deactivatedByUserId").GetInt32(),
            after.GetProperty("deactivatedByUserId").GetInt32());

        Assert.Equal(
            before.GetProperty("deactivatedAtUtc").GetDateTime(),
            after.GetProperty("deactivatedAtUtc").GetDateTime());
    }

    [Fact]
    public async Task Deactivate_UnknownAssignment_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var response = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/2147483000/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // =========================================================
    // RE-CREATE AFTER DEACTIVATION
    // =========================================================

    [Fact]
    public async Task Create_AfterPreviousAssignmentDeactivated_ReturnsCreated()
    {
        var token = await CreateTokenAsync();

        var setup =
            await CreateCommonBranchSetupAsync(token);

        var firstAssignmentId = await CreateAssignmentAsync(
            token,
            setup.UserId,
            setup.WarehouseId);

        var deactivateResponse = await SendAsync(
            HttpMethod.Patch,
            $"{BaseUrl}/{firstAssignmentId}/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.NoContent,
            deactivateResponse.StatusCode);

        var secondResponse = await SendAsync(
            HttpMethod.Post,
            BaseUrl,
            token,
            CreateRequest(
                setup.UserId,
                setup.WarehouseId));

        Assert.Equal(
            HttpStatusCode.Created,
            secondResponse.StatusCode);

        var body = await secondResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var secondAssignmentId =
            body.GetProperty("id").GetInt32();

        Assert.NotEqual(
            firstAssignmentId,
            secondAssignmentId);

        Assert.True(
            body.GetProperty("isActive").GetBoolean());
    }
}
