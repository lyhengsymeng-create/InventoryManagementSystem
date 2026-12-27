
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
public sealed class UserBranchAssignmentApiTests :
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

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private readonly HashSet<string> _createdEmails =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<int> _createdUserIds = [];

    private readonly HashSet<int> _createdBranchIds = [];

    public UserBranchAssignmentApiTests(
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
            _createdBranchIds.Count == 0)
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

        // Delete assignments before their referenced users and branches.
        await db.UserBranchAssignments
            .Where(a =>
                _createdUserIds.Contains(a.UserId) ||
                _createdUserIds.Contains(a.AssignedByUserId) ||
                (a.DeactivatedByUserId.HasValue &&
                 _createdUserIds.Contains(a.DeactivatedByUserId.Value)) ||
                _createdBranchIds.Contains(a.BranchId))
            .ExecuteDeleteAsync();

        if (_createdBranchIds.Count > 0)
        {
            await db.Branches
                .Where(b => _createdBranchIds.Contains(b.Id))
                .ExecuteDeleteAsync();
        }

        if (_createdUserIds.Count > 0)
        {
            await db.Users
                .Where(u => _createdUserIds.Contains(u.Id))
                .ExecuteDeleteAsync();
        }


        _createdEmails.Clear();
        _createdUserIds.Clear();
        _createdBranchIds.Clear();
    }

    // TEST DATA HELPERS
    private async Task<int> CreateUserAsync()
    {
        var email = $"uba-{Guid.NewGuid():N}@example.com";

        _createdEmails.Add(email);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                fullName = "User Branch Assignment Test",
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
            Code = $"UBA-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            Name = "User Branch Assignment Test Branch",
            Address = "Integration Test",
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Branches.Add(branch);

        await db.SaveChangesAsync();

        _createdBranchIds.Add(branch.Id);

        return branch.Id;
    }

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
                $"uba-{userId}@example.com"),

            new Claim(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(
                ClaimTypes.Name,
                "User Branch Assignment Test"),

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

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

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
        int branchId)
    {
        return new
        {
            userId,
            branchId
        };
    }

    private async Task<int> CreateAssignmentAsync(
        string token,
        int userId,
        int branchId)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("id").GetInt32();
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

    private async Task<JsonElement> GetAssignmentFromDatabaseAsync(
        int assignmentId)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        var assignment = await db.UserBranchAssignments
            .AsNoTracking()
            .SingleAsync(a => a.Id == assignmentId);

        return JsonSerializer.SerializeToElement(new
        {
            id = assignment.Id,
            userId = assignment.UserId,
            branchId = assignment.BranchId,
            isActive = assignment.IsActive,
            createdAtUtc = assignment.CreatedAtUtc,
            assignedByUserId = assignment.AssignedByUserId,
            deactivatedAtUtc = assignment.DeactivatedAtUtc,
            deactivatedByUserId = assignment.DeactivatedByUserId
        });
    }

    // AUTHENTICATION TESTS
    [Fact]
    public async Task GetAll_Anonymous_ReturnsUnauthorized()
    {
        var response = await SendAsync(
            HttpMethod.Get,
            "/api/user-branch-assignments");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }


    // AUTHORIZATION TESTS
    [Theory]
    [InlineData(UserRoles.STAFF)]
    [InlineData(UserRoles.MANAGER)]
    public async Task GetAll_NonAdmin_ReturnsForbidden(
        string role)
    {
        var token = await CreateTokenAsync(role);

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/user-branch-assignments",
            token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_Staff_ReturnsForbidden()
    {
        var token = await CreateTokenAsync(UserRoles.STAFF);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(1, 1));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }


    // GET TESTS
    [Fact]
    public async Task GetAll_Admin_ReturnsOkAndContainsAssignment()
    {
        var token = await CreateTokenAsync();
        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        var assignmentId = await CreateAssignmentAsync(
            token,
            userId,
            branchId);

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/user-branch-assignments",
            token);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(JsonValueKind.Array, body.ValueKind);

        Assert.Contains(
            body.EnumerateArray(),
            item => item.GetProperty("id").GetInt32() == assignmentId);
    }

    [Fact]
    public async Task GetById_ExistingAssignment_ReturnsOk()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        var assignmentId = await CreateAssignmentAsync(
            token,
            userId,
            branchId);

        var response = await SendAsync(
            HttpMethod.Get,
            $"/api/user-branch-assignments/{assignmentId}",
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
            userId,
            body.GetProperty("userId").GetInt32());

        Assert.Equal(
            branchId,
            body.GetProperty("branchId").GetInt32());

        Assert.True(
            body.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task GetById_UnknownAssignment_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var response = await SendAsync(
            HttpMethod.Get,
            "/api/user-branch-assignments/2147483000",
            token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // CREATE TESTS
    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedAndPersistsAudit()
    {
        var token = await CreateTokenAsync();
        var actorId = GetUserIdFromToken(token);
        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var assignmentId = body.GetProperty("id").GetInt32();

        var saved = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        Assert.Equal(userId, saved.GetProperty("userId").GetInt32());
        Assert.Equal(branchId, saved.GetProperty("branchId").GetInt32());

        Assert.Equal(
            actorId,
            saved.GetProperty("assignedByUserId").GetInt32());

        Assert.True(saved.GetProperty("isActive").GetBoolean());

        Assert.Equal(
            JsonValueKind.Null,
            saved.GetProperty("deactivatedAtUtc").ValueKind);

        Assert.Equal(
            JsonValueKind.Null,
            saved.GetProperty("deactivatedByUserId").ValueKind);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public async Task Create_InvalidIds_ReturnsBadRequest(
        int userId,
        int branchId)
    {
        var token = await CreateTokenAsync();

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownUser_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var branchId = await CreateBranchAsync();

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(2147483000, branchId));

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownBranch_ReturnsNotFound()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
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

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        await SetUserActiveAsync(userId, false);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_InactiveBranch_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync(isActive: false);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateActiveAssignment_ReturnsConflict()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        await CreateAssignmentAsync(
            token,
            userId,
            branchId);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }


    // DEACTIVATE TESTS

    [Fact]
    public async Task Deactivate_ActiveAssignment_ReturnsNoContentAndSavesAudit()
    {
        var token = await CreateTokenAsync();

        var actorId = GetUserIdFromToken(token);

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        var assignmentId = await CreateAssignmentAsync(
            token,
            userId,
            branchId);

        var response = await SendAsync(
            HttpMethod.Patch,
            $"/api/user-branch-assignments/{assignmentId}/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var saved = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        Assert.False(saved.GetProperty("isActive").GetBoolean());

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

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        var assignmentId = await CreateAssignmentAsync(
            firstToken,
            userId,
            branchId);

        var firstResponse = await SendAsync(
            HttpMethod.Patch,
            $"/api/user-branch-assignments/{assignmentId}/deactivate",
            firstToken);

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        var before = await GetAssignmentFromDatabaseAsync(
            assignmentId);

        var secondResponse = await SendAsync(
            HttpMethod.Patch,
            $"/api/user-branch-assignments/{assignmentId}/deactivate",
            secondToken);

        Assert.Equal(
            HttpStatusCode.NoContent,
            secondResponse.StatusCode);

        var after = await GetAssignmentFromDatabaseAsync(
            assignmentId);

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
            "/api/user-branch-assignments/2147483000/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // REACTIVATION / UNIQUE INDEX TEST
    [Fact]
    public async Task Create_AfterPreviousAssignmentDeactivated_ReturnsCreated()
    {
        var token = await CreateTokenAsync();

        var userId = await CreateUserAsync();
        var branchId = await CreateBranchAsync();

        var firstAssignmentId = await CreateAssignmentAsync(
            token,
            userId,
            branchId);

        var deactivateResponse = await SendAsync(
            HttpMethod.Patch,
            $"/api/user-branch-assignments/{firstAssignmentId}/deactivate",
            token);

        Assert.Equal(
            HttpStatusCode.NoContent,
            deactivateResponse.StatusCode);

        var secondResponse = await SendAsync(
            HttpMethod.Post,
            "/api/user-branch-assignments",
            token,
            CreateRequest(userId, branchId));

        Assert.Equal(
            HttpStatusCode.Created,
            secondResponse.StatusCode);

        var body = await secondResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var secondAssignmentId = body.GetProperty("id").GetInt32();

        Assert.NotEqual(
            firstAssignmentId,
            secondAssignmentId);

        Assert.True(
            body.GetProperty("isActive").GetBoolean());
    }

    private static int GetUserIdFromToken(string token)
    {
        var jwt = new JwtSecurityTokenHandler()
            .ReadJwtToken(token);

        var value = jwt.Claims.First(
            c => c.Type == ClaimTypes.NameIdentifier).Value;

        return int.Parse(value);
    }
}
