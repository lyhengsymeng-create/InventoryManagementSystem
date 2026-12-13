
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using backend.Data;
using backend.DTOs.StockReconciliations;
using backend.Models;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace backend.Tests;

[Collection("Product Database Tests")]
public sealed class StockReconciliationApiTests :
    IClassFixture<CustomWebApplicationFactory>,
    IAsyncLifetime
{
    private const string DatabaseName =
        "inventory_management_integration_test";

    private const string ApiUrl =
        "/api/stock-reconciliations";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private readonly HashSet<string> _emails = new();
    private readonly HashSet<string> _warehouseCodes = new();
    private readonly HashSet<string> _productSkus = new();

    public StockReconciliationApiTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    // =========================================================
    // 1. CREATE DRAFT
    // =========================================================

    [Fact]
    public async Task CreateDraft_WithExistingInventory_CreatesSnapshot()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockAsync(
            quantityOnHand: 125.500m,
            quantityReserved: 10m);

        var response = await SendAsync(
            HttpMethod.Post,
            ApiUrl,
            actor,
            new CreateStockReconciliationRequestDto
            {
                WarehouseLocationId = stock.LocationId,
                Reason = "Integration test",
                Notes = "Initial snapshot"
            });

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Expected Created but got {response.StatusCode}. " +
            $"Response Body: {responseBody}");

        var result = await ReadResponseAsync(response);

        Assert.True(result.Id > 0);
        Assert.Equal(StockReconciliationStatus.Draft, result.Status);
        Assert.Equal(stock.LocationId, result.WarehouseLocationId);
        Assert.Equal(actor.UserId, result.CreatedByUserId);
        Assert.Equal("Integration test", result.Reason);
        Assert.Equal("Initial snapshot", result.Notes);

        Assert.Single(result.Items);

        var item = result.Items.Single();

        Assert.Equal(stock.ProductId, item.ProductId);
        Assert.Equal(125.500m, item.SystemQuantity);
        Assert.Null(item.CountedQuantity);
        Assert.Null(item.Variance);

        Assert.Equal(1, result.ItemCount);
        Assert.Equal(0, result.CountedItemCount);

        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var saved = await db.StockReconciliations
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == result.Id);

        Assert.Equal(StockReconciliationStatus.Draft, saved.Status);
        Assert.Equal(actor.UserId, saved.CreatedByUserId);
        Assert.Single(saved.Items);

        var balance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.LocationId);

        Assert.Equal(125.500m, balance.QuantityOnHand);
        Assert.Equal(10m, balance.QuantityReserved);
    }

    // =========================================================
    // 2. GET BY ID
    // =========================================================

    [Fact]
    public async Task GetById_ByOwner_ReturnsReconciliation()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockAsync(50m, 0m);

        var created = await CreateDraftAsync(actor, stock);

        var response = await SendAsync(
            HttpMethod.Get,
            $"{ApiUrl}/{created.Id}",
            actor);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await ReadResponseAsync(response);

        Assert.Equal(created.Id, result.Id);
        Assert.Equal(actor.UserId, result.CreatedByUserId);
        Assert.Equal(StockReconciliationStatus.Draft, result.Status);
    }

    // =========================================================
    // 3. OWNERSHIP AUTHORIZATION
    // =========================================================

    [Fact]
    public async Task GetById_ByDifferentStaff_ReturnsNotFound()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var otherStaff = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockAsync(50m, 0m);
        var created = await CreateDraftAsync(owner, stock);

        var response = await SendAsync(
            HttpMethod.Get,
            $"{ApiUrl}/{created.Id}",
            otherStaff);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ByManager_ReturnsReconciliation()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var manager = await CreateActorAsync(UserRoles.MANAGER);

        var stock = await CreateStockAsync(50m, 0m);
        var created = await CreateDraftAsync(owner, stock);

        var response = await SendAsync(
            HttpMethod.Get,
            $"{ApiUrl}/{created.Id}",
            manager);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // =========================================================
    // 4. UPDATE COUNT
    // =========================================================

    [Fact]
    public async Task UpdateCount_WithValidQuantity_UpdatesCount()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(actor, stock);
        var item = Assert.Single(created.Items);

        var response = await SendAsync(
            HttpMethod.Put,
            $"{ApiUrl}/{created.Id}/items/{item.Id}/count",
            actor,
            new UpdateStockReconciliationCountRequestDto
            {
                CountedQuantity = 95.500m,
                Notes = "Physical count"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await ReadResponseAsync(response);
        var updatedItem = Assert.Single(result.Items);

        Assert.Equal(95.500m, updatedItem.CountedQuantity);
        Assert.Equal(-4.500m, updatedItem.Variance);
        Assert.Equal(1, result.CountedItemCount);

        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var savedItem = await db.StockReconciliationItems
            .AsNoTracking()
            .SingleAsync(x => x.Id == item.Id);

        Assert.Equal(95.500m, savedItem.CountedQuantity);
        Assert.Equal("Physical count", savedItem.Notes);
    }

    [Fact]
    public async Task UpdateCount_ByDifferentStaff_ReturnsNotFound()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var other = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockAsync(100m, 0m);
        var created = await CreateDraftAsync(owner, stock);
        var item = Assert.Single(created.Items);

        var response = await SendAsync(
            HttpMethod.Put,
            $"{ApiUrl}/{created.Id}/items/{item.Id}/count",
            other,
            new UpdateStockReconciliationCountRequestDto
            {
                CountedQuantity = 90m
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCount_WithNegativeQuantity_ReturnsBadRequest()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(actor, stock);
        var item = Assert.Single(created.Items);

        var response = await SendAsync(
            HttpMethod.Put,
            $"{ApiUrl}/{created.Id}/items/{item.Id}/count",
            actor,
            new UpdateStockReconciliationCountRequestDto
            {
                CountedQuantity = -1m
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // =========================================================
    // 5. POST POSITIVE VARIANCE
    // =========================================================

    [Fact]
    public async Task Post_WithPositiveVariance_IncreasesInventory()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(manager, stock);
        var item = Assert.Single(created.Items);

        await UpdateCountAsync(
            manager,
            created.Id,
            item.Id,
            110m);

        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/post",
            manager);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await ReadResponseAsync(response);

        Assert.Equal(StockReconciliationStatus.Posted, result.Status);
        Assert.Equal(manager.UserId, result.PostedByUserId);
        Assert.NotNull(result.PostedAtUtc);

        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var balance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.LocationId);

        Assert.Equal(110m, balance.QuantityOnHand);

        var movement = await db.StockMovements
            .AsNoTracking()
            .Where(x => x.CreatedByUserId == manager.UserId)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync();

        Assert.NotNull(movement);
        Assert.Equal(StockMovementType.AdjustmentIn, movement.MovementType);
        Assert.Equal(StockMovementStatus.Posted, movement.Status);
    }

    // =========================================================
    // 6. POST NEGATIVE VARIANCE
    // =========================================================

    [Fact]
    public async Task Post_WithNegativeVariance_DecreasesInventory()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(manager, stock);
        var item = Assert.Single(created.Items);

        await UpdateCountAsync(
            manager,
            created.Id,
            item.Id,
            90m);

        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/post",
            manager);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await ReadResponseAsync(response);

        Assert.Equal(StockReconciliationStatus.Posted, result.Status);

        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var balance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.LocationId);

        Assert.Equal(90m, balance.QuantityOnHand);

        var movement = await db.StockMovements
            .AsNoTracking()
            .Where(x => x.CreatedByUserId == manager.UserId)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync();

        Assert.NotNull(movement);
        Assert.Equal(StockMovementType.AdjustmentOut, movement.MovementType);
        Assert.Equal(StockMovementStatus.Posted, movement.Status);
    }

    // =========================================================
    // 7. POST REQUIRES ALL ITEMS COUNTED
    // =========================================================
    [Fact]
    public async Task Post_WithUncountedItems_ReturnsConflict()
    {
        // Arrange
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(manager, stock);

        var item = Assert.Single(created.Items);
        Assert.Null(item.CountedQuantity);

        // Act
        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/post",
            manager);

        var responseBody =
            await response.Content.ReadAsStringAsync();

        // Assert HTTP response
        Assert.True(
            response.StatusCode == HttpStatusCode.Conflict,
            $"Expected Conflict but got {response.StatusCode}. " +
            $"Response Body: {responseBody}");

        // Assert database state remains Draft
        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var saved = await db.StockReconciliations
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == created.Id);

        Assert.Equal(StockReconciliationStatus.Draft, saved.Status);

        var savedItem = Assert.Single(saved.Items);
        Assert.Null(savedItem.CountedQuantity);
    }


    // =========================================================
    // 8. SNAPSHOT CONFLICT
    // =========================================================

    [Fact]
    public async Task Post_WhenInventoryChangedAfterSnapshot_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(manager, stock);
        var item = Assert.Single(created.Items);

        await UpdateCountAsync(
            manager,
            created.Id,
            item.Id,
            100m);

        await using (var dbScope = await CreateDbContextAsync())
        {
            var db = dbScope.Db;

            var balance = await db.InventoryBalances
                .SingleAsync(x =>
                    x.ProductId == stock.ProductId &&
                    x.WarehouseLocationId == stock.LocationId);

            balance.QuantityOnHand = 120m;
            balance.UpdatedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync();
        }

        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/post",
            manager);

        Assert.True(
            response.StatusCode == HttpStatusCode.Conflict ||
            response.StatusCode == HttpStatusCode.BadRequest,
            $"Unexpected response: {response.StatusCode}");

        await using var verifyDbScope = await CreateDbContextAsync();
        var verifyDb = verifyDbScope.Db;

        var saved = await verifyDb.StockReconciliations
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.Equal(StockReconciliationStatus.Draft, saved.Status);

        var balanceAfter = await verifyDb.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.LocationId);

        Assert.Equal(120m, balanceAfter.QuantityOnHand);
    }

    // =========================================================
    // 9. CANCEL DRAFT
    // =========================================================

    [Fact]
    public async Task CancelDraft_ByOwner_CancelsReconciliation()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(actor, stock);

        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/cancel",
            actor);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var saved = await db.StockReconciliations
            .AsNoTracking()
            .SingleAsync(x => x.Id == created.Id);

        Assert.Equal(StockReconciliationStatus.Cancelled, saved.Status);
    }

    [Fact]
    public async Task CancelDraft_ByDifferentStaff_ReturnsNotFound()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var other = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockAsync(100m, 0m);
        var created = await CreateDraftAsync(owner, stock);

        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/cancel",
            other);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // =========================================================
    // 10. AUTHORIZATION
    // =========================================================

    [Fact]
    public async Task Post_ByStaff_ReturnsForbidden()
    {
        var staff = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockAsync(100m, 0m);

        var created = await CreateDraftAsync(staff, stock);
        var item = Assert.Single(created.Items);

        await UpdateCountAsync(
            staff,
            created.Id,
            item.Id,
            100m);

        var response = await SendAsync(
            HttpMethod.Post,
            $"{ApiUrl}/{created.Id}/post",
            staff);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync($"{ApiUrl}/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private async Task<StockReconciliationResponseDto> CreateDraftAsync(
        TestActor actor,
        TestStock stock)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            ApiUrl,
            actor,
            new CreateStockReconciliationRequestDto
            {
                WarehouseLocationId = stock.LocationId,
                Reason = "Test reconciliation",
                Notes = "Created by integration test"
            });

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Expected Created but got {response.StatusCode}. " +
            $"Response Body: {responseBody}");

        return await ReadResponseAsync(response);
    }

    private async Task UpdateCountAsync(
        TestActor actor,
        int reconciliationId,
        int itemId,
        decimal quantity)
    {
        var response = await SendAsync(
            HttpMethod.Put,
            $"{ApiUrl}/{reconciliationId}/items/{itemId}/count",
            actor,
            new UpdateStockReconciliationCountRequestDto
            {
                CountedQuantity = quantity,
                Notes = "Integration test count"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        TestActor? actor = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (actor is not null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    actor.Token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _client.SendAsync(request);
    }

    private static async Task<StockReconciliationResponseDto>
        ReadResponseAsync(HttpResponseMessage response)
    {
        var result = await response.Content
            .ReadFromJsonAsync<StockReconciliationResponseDto>();

        return result ??
            throw new InvalidOperationException(
                "Response body was empty or invalid.");
    }

    private async Task<TestActor> CreateActorAsync(string role)
    {
        var email =
            $"reconciliation-{Guid.NewGuid():N}@example.com";

        _emails.Add(email);
        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var user = new User
        {
            FullName = $"Reconciliation {role} Test",
            Email = email,
            PasswordHash = "integration-test-password-hash",
            Role = role,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Users.Add(user);

        await db.SaveChangesAsync();

        return new TestActor(
            user.Id,
            role,
            CreateJwtToken(user.Id, email, role));
    }

    private async Task<TestStock> CreateStockAsync(
        decimal quantityOnHand,
        decimal quantityReserved)
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var warehouseCode = $"RCT-{suffix}";
        var sku = $"RCS-{suffix}";

        _warehouseCodes.Add(warehouseCode);
        _productSkus.Add(sku);

        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var warehouse = new Warehouse
        {
            Code = warehouseCode,
            Name = $"Reconciliation Warehouse {suffix}",
            WarehouseType = WarehouseTypes.CENTRAL,
            OwnerBranchId = null,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Warehouses.Add(warehouse);

        await db.SaveChangesAsync();

        var location = new WarehouseLocation
        {
            WarehouseId = warehouse.Id,
            Code = $"RCL-{suffix}",
            Name = $"Reconciliation Location {suffix}",
            LocationType = WarehouseLocationTypes.SELLABLE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var product = new Product
        {
            Name = $"Reconciliation Product {suffix}",
            SKU = sku,
            UnitPrice = 10m,
            Quantity = 0,
            CategoryId = null
        };

        db.WarehouseLocations.Add(location);
        db.Products.Add(product);

        await db.SaveChangesAsync();

        db.InventoryBalances.Add(new InventoryBalance
        {
            ProductId = product.Id,
            WarehouseLocationId = location.Id,
            QuantityOnHand = quantityOnHand,
            QuantityReserved = quantityReserved,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        return new TestStock(
            warehouse.Id,
            location.Id,
            product.Id);
    }

    private string CreateJwtToken(
        int userId,
        string email,
        string role)
    {
        var config = _factory.Services
            .GetRequiredService<IConfiguration>();

        var issuer = config["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Missing JWT issuer.");

        var audience = config["Jwt:Audience"]
            ?? throw new InvalidOperationException("Missing JWT audience.");

        var encodedKey = config["Jwt:Key"]
            ?? throw new InvalidOperationException("Missing JWT key.");

        var keyBytes = Convert.FromBase64String(encodedKey);

        if (keyBytes.Length != 32)
        {
            throw new InvalidOperationException(
                "JWT key must be exactly 32 bytes.");
        }

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, email),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(keyBytes);

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            DateTime.UtcNow.AddMinutes(-1),
            DateTime.UtcNow.AddMinutes(10),
            credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<TestDbScope> CreateDbContextAsync()
    {
        var scope = _factory.Services.CreateAsyncScope();

        try
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            TestDatabaseSafety.Validate(
                db.Database.GetConnectionString());

            var databaseName =
                db.Database.GetDbConnection().Database;

            if (databaseName != DatabaseName)
            {
                throw new InvalidOperationException(
                    $"Wrong database. Expected: {DatabaseName}, Actual: {databaseName}");
            }

            return new TestDbScope(db, scope);
        }
        catch
        {
            await scope.DisposeAsync();
            throw;
        }
    }

    // =========================================================
    // CLEANUP
    // =========================================================

    public async Task DisposeAsync()
    {
        await using var dbScope = await CreateDbContextAsync();
        var db = dbScope.Db;

        var userIds = await db.Users
            .Where(x => _emails.Contains(x.Email))
            .Select(x => x.Id)
            .ToListAsync();

        var reconciliationIds = await db.StockReconciliations
            .Where(x =>
                userIds.Contains(x.CreatedByUserId) ||
                (x.PostedByUserId.HasValue &&
                 userIds.Contains(x.PostedByUserId.Value)))
            .Select(x => x.Id)
            .ToListAsync();

        if (reconciliationIds.Count > 0)
        {
            await db.StockReconciliationItems
                .Where(x =>
                    reconciliationIds.Contains(x.StockReconciliationId))
                .ExecuteDeleteAsync();

            await db.StockReconciliations
                .Where(x => reconciliationIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        var warehouseIds = await db.Warehouses
            .Where(x => _warehouseCodes.Contains(x.Code))
            .Select(x => x.Id)
            .ToListAsync();

        var productIds = await db.Products
            .Where(x => _productSkus.Contains(x.SKU))
            .Select(x => x.Id)
            .ToListAsync();

        var locationIds = await db.WarehouseLocations
            .Where(x => warehouseIds.Contains(x.WarehouseId))
            .Select(x => x.Id)
            .ToListAsync();

        // Remove movements created by these test users.
        var movementIds = await db.StockMovements
            .Where(x =>
                userIds.Contains(x.CreatedByUserId) ||
                (x.PostedByUserId.HasValue &&
                 userIds.Contains(x.PostedByUserId.Value)))
            .Select(x => x.Id)
            .ToListAsync();

        if (movementIds.Count > 0)
        {
            await db.StockMovementItems
                .Where(x => movementIds.Contains(x.StockMovementId))
                .ExecuteDeleteAsync();

            await db.StockMovements
                .Where(x => movementIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        await db.InventoryBalances
            .Where(x =>
                productIds.Contains(x.ProductId) ||
                locationIds.Contains(x.WarehouseLocationId))
            .ExecuteDeleteAsync();

        if (locationIds.Count > 0)
        {
            await db.WarehouseLocations
                .Where(x => locationIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        if (warehouseIds.Count > 0)
        {
            await db.Warehouses
                .Where(x => warehouseIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        if (productIds.Count > 0)
        {
            await db.Products
                .Where(x => productIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        if (userIds.Count > 0)
        {
            await db.Users
                .Where(x => userIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }
    }

    // =========================================================
    // RECORDS
    // =========================================================

    private sealed record TestActor(
        int UserId,
        string Role,
        string Token);

    private sealed record TestStock(
        int WarehouseId,
        int LocationId,
        int ProductId);

    private sealed class TestDbScope : IAsyncDisposable
    {
        private readonly AsyncServiceScope _scope;

        public AppDbContext Db { get; }

        public TestDbScope(
            AppDbContext db,
            AsyncServiceScope scope)
        {
            Db = db;
            _scope = scope;
        }

        public ValueTask DisposeAsync()
        {
            return _scope.DisposeAsync();
        }
    }
}
