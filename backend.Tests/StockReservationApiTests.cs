
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using backend.Data;
using backend.DTOs.StockReservations;
using backend.Models;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace backend.Tests;

[Collection("Product Database Tests")]
public sealed class StockReservationApiTests :
    IClassFixture<CustomWebApplicationFactory>,
    IAsyncLifetime
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private const string BasePath = "/api/stock-reservations";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private readonly HashSet<string> _createdTestEmails =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _createdWarehouseCodes =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _createdProductSkus =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions JsonOptions =
        CreateJsonOptions();

    public StockReservationApiTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    // ============================================================
    // CLEANUP
    // ============================================================

    public async Task DisposeAsync()
    {
        if (_createdTestEmails.Count == 0 &&
            _createdWarehouseCodes.Count == 0 &&
            _createdProductSkus.Count == 0)
        {
            return;
        }

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        var userIds = await db.Users
            .Where(x => _createdTestEmails.Contains(x.Email))
            .Select(x => x.Id)
            .ToListAsync();

        var warehouseIds = await db.Warehouses
            .Where(x => _createdWarehouseCodes.Contains(x.Code))
            .Select(x => x.Id)
            .ToListAsync();

        var productIds = await db.Products
            .Where(x => _createdProductSkus.Contains(x.SKU))
            .Select(x => x.Id)
            .ToListAsync();

        var locationIds = await db.WarehouseLocations
            .Where(x => warehouseIds.Contains(x.WarehouseId))
            .Select(x => x.Id)
            .ToListAsync();

        // Delete reservations before dependent records.
        await db.StockReservations
            .Where(x =>
                userIds.Contains(x.CreatedByUserId) ||
                productIds.Contains(x.ProductId) ||
                locationIds.Contains(x.WarehouseLocationId))
            .ExecuteDeleteAsync();

        // Delete inventory balances.
        await db.InventoryBalances
            .Where(x =>
                productIds.Contains(x.ProductId) ||
                locationIds.Contains(x.WarehouseLocationId))
            .ExecuteDeleteAsync();

        // Delete warehouse locations.
        if (locationIds.Count > 0)
        {
            await db.WarehouseLocations
                .Where(x => locationIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        // Delete warehouses.
        if (warehouseIds.Count > 0)
        {
            await db.Warehouses
                .Where(x => warehouseIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        // Delete products.
        if (productIds.Count > 0)
        {
            await db.Products
                .Where(x => productIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        // Delete users last.
        if (userIds.Count > 0)
        {
            await db.Users
                .Where(x => userIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }
    }

    // ============================================================
    // 1. AUTHENTICATION
    // ============================================================

    [Theory]
    [InlineData("POST", "/api/stock-reservations")]
    [InlineData("GET", "/api/stock-reservations/2147483647")]
    [InlineData("POST", "/api/stock-reservations/2147483647/release")]
    public async Task StockReservations_WithoutToken_ReturnsUnauthorized(
        string method,
        string path)
    {
        using var response = await SendAsync(
            new HttpMethod(method),
            path,
            body: method == "POST"
                ? new { quantity = 1m }
                : null);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/stock-reservations")]
    [InlineData("GET", "/api/stock-reservations/2147483647")]
    [InlineData("POST", "/api/stock-reservations/2147483647/release")]
    public async Task StockReservations_UserWithoutPermission_ReturnsForbidden(
        string method,
        string path)
    {
        var actor = await CreateActorAsync("GUEST");

        using var response = await SendAsync(
            new HttpMethod(method),
            path,
            actor.Token,
            method == "POST"
                ? new { quantity = 1m }
                : null);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // ============================================================
    // 2. CREATE RESERVATION
    // ============================================================

    [Fact]
    public async Task Staff_CreateReservation_ReturnsCreated_AndReservesStock()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var request = new StockReservationCreateRequestDto
        {
            ProductId = stock.ProductId,
            WarehouseLocationId = stock.LocationId,
            Quantity = 5m,
            Reason = "Customer order",
            Notes = "Reservation integration test"
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request);

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Expected 201 Created but got " +
            $"{(int)response.StatusCode} {response.StatusCode}. " +
            $"Response: {body}");

        var result =
            JsonSerializer.Deserialize<StockReservationResponseDto>(
                body,
                JsonOptions);

        Assert.NotNull(result);

        Assert.True(result.Id > 0);
        Assert.StartsWith("RS-", result.ReferenceNumber);

        Assert.Equal(stock.ProductId, result.ProductId);
        Assert.Equal(stock.LocationId, result.WarehouseLocationId);

        Assert.Equal(5m, result.Quantity);
        Assert.Equal(0m, result.ReleasedQuantity);
        Assert.Equal(5m, result.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.Active,
            result.Status);

        Assert.Equal(actor.UserId, result.CreatedByUserId);

        Assert.Equal("Customer order", result.Reason);
        Assert.Equal(
            "Reservation integration test",
            result.Notes);

        // Reservation must not reduce QuantityOnHand.
        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(20m, balance.QuantityOnHand);
        Assert.Equal(5m, balance.QuantityReserved);
        Assert.Equal(15m, balance.AvailableQuantity);

        // Verify persisted reservation in PostgreSQL.
        var savedReservation =
            await GetReservationFromDatabaseAsync(result.Id);

        Assert.Equal(result.Id, savedReservation.Id);
        Assert.Equal(stock.ProductId, savedReservation.ProductId);
        Assert.Equal(stock.LocationId, savedReservation.WarehouseLocationId);

        Assert.Equal(5m, savedReservation.Quantity);
        Assert.Equal(0m, savedReservation.ReleasedQuantity);
        Assert.Equal(5m, savedReservation.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.Active,
            savedReservation.Status);

        Assert.Equal(actor.UserId, savedReservation.CreatedByUserId);
    }

    [Fact]
    public async Task CreateReservation_WithZeroQuantity_ReturnsBadRequest()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var request = new
        {
            productId = stock.ProductId,
            warehouseLocationId = stock.LocationId,
            quantity = 0m
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_WithInsufficientStock_ReturnsConflict()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 10m,
            quantityReserved: 4m);

        var request = new StockReservationCreateRequestDto
        {
            ProductId = stock.ProductId,
            WarehouseLocationId = stock.LocationId,
            Quantity = 7m
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(10m, balance.QuantityOnHand);
        Assert.Equal(4m, balance.QuantityReserved);
        Assert.Equal(6m, balance.AvailableQuantity);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        var reservationCount = await db.StockReservations
            .CountAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.LocationId);

        Assert.Equal(0, reservationCount);
    }

    [Fact]
    public async Task CreateReservation_WithInactiveLocation_ReturnsConflict()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 10m,
            locationActive: false);

        var request = CreateRequest(stock, 2m);

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(10m, balance.QuantityOnHand);
        Assert.Equal(0m, balance.QuantityReserved);
    }

    [Fact]
    public async Task CreateReservation_FromNonSellableLocation_ReturnsConflict()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 10m,
            locationType: WarehouseLocationTypes.DAMAGED);

        var request = CreateRequest(stock, 2m);

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(10m, balance.QuantityOnHand);
        Assert.Equal(0m, balance.QuantityReserved);
    }

    [Fact]
    public async Task CreateReservation_FromInactiveWarehouse_ReturnsConflict()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 10m,
            warehouseActive: false);

        var request = CreateRequest(stock, 2m);

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request);

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(10m, balance.QuantityOnHand);
        Assert.Equal(0m, balance.QuantityReserved);
    }

    // ============================================================
    // 3. GET RESERVATION
    // ============================================================

    [Fact]
    public async Task GetReservation_ExistingReservation_ReturnsOk()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var reservationId = await CreateReservationAsync(
            actor.Token,
            stock,
            quantity: 5m);

        using var response = await SendAsync(
            HttpMethod.Get,
            $"{BasePath}/{reservationId}",
            actor.Token);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync
                <StockReservationResponseDto>(JsonOptions);

        Assert.NotNull(result);
        Assert.Equal(reservationId, result.Id);
        Assert.Equal(stock.ProductId, result.ProductId);
        Assert.Equal(5m, result.Quantity);

        Assert.Equal(
            StockReservationStatus.Active,
            result.Status);
    }

    [Fact]
    public async Task GetReservation_NonExistingId_ReturnsNotFound()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        using var response = await SendAsync(
            HttpMethod.Get,
            $"{BasePath}/2147483647",
            actor.Token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // ============================================================
    // 4. PARTIAL RELEASE
    // ============================================================

    [Fact]
    public async Task ReleaseReservation_Partially_ReturnsOk_AndUpdatesBalance()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var reservationId = await CreateReservationAsync(
            actor.Token,
            stock,
            quantity: 10m);

        var request = new StockReservationReleaseRequestDto
        {
            Quantity = 4m
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"{BasePath}/{reservationId}/release",
            actor.Token,
            request);

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK but got " +
            $"{(int)response.StatusCode} {response.StatusCode}. " +
            $"Response: {body}");

        var result =
            JsonSerializer.Deserialize<StockReservationResponseDto>(
                body,
                JsonOptions);

        Assert.NotNull(result);

        Assert.Equal(reservationId, result.Id);
        Assert.Equal(10m, result.Quantity);
        Assert.Equal(4m, result.ReleasedQuantity);
        Assert.Equal(6m, result.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.PartiallyReleased,
            result.Status);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(20m, balance.QuantityOnHand);
        Assert.Equal(6m, balance.QuantityReserved);
        Assert.Equal(14m, balance.AvailableQuantity);

        // Verify persisted reservation after partial release.
        var savedReservation =
            await GetReservationFromDatabaseAsync(reservationId);

        Assert.Equal(10m, savedReservation.Quantity);
        Assert.Equal(4m, savedReservation.ReleasedQuantity);
        Assert.Equal(6m, savedReservation.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.PartiallyReleased,
            savedReservation.Status);
    }

    // ============================================================
    // 5. FULL RELEASE
    // ============================================================

    [Fact]
    public async Task ReleaseReservation_Fully_ReturnsOk_AndUpdatesStatus()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var reservationId = await CreateReservationAsync(
            actor.Token,
            stock,
            quantity: 10m);

        var request = new StockReservationReleaseRequestDto
        {
            Quantity = 10m
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"{BasePath}/{reservationId}/release",
            actor.Token,
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync
                <StockReservationResponseDto>(JsonOptions);

        Assert.NotNull(result);

        Assert.Equal(10m, result.Quantity);
        Assert.Equal(10m, result.ReleasedQuantity);
        Assert.Equal(0m, result.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.Released,
            result.Status);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(20m, balance.QuantityOnHand);
        Assert.Equal(0m, balance.QuantityReserved);
        Assert.Equal(20m, balance.AvailableQuantity);

        // Verify persisted full release.
        var savedReservation =
            await GetReservationFromDatabaseAsync(reservationId);

        Assert.Equal(10m, savedReservation.Quantity);
        Assert.Equal(10m, savedReservation.ReleasedQuantity);
        Assert.Equal(0m, savedReservation.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.Released,
            savedReservation.Status);
    }

    // ============================================================
    // 6. RELEASE VALIDATION
    // ============================================================

    [Fact]
    public async Task ReleaseReservation_ExceedingRemainingQuantity_ReturnsConflict()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var reservationId = await CreateReservationAsync(
            actor.Token,
            stock,
            quantity: 10m);

        // Release 4 first. Remaining quantity = 6.
        using (var firstResponse = await SendAsync(
            HttpMethod.Post,
            $"{BasePath}/{reservationId}/release",
            actor.Token,
            new StockReservationReleaseRequestDto
            {
                Quantity = 4m
            }))
        {
            Assert.Equal(
                HttpStatusCode.OK,
                firstResponse.StatusCode);
        }

        // Attempt to release 7 when only 6 remains.
        using var secondResponse = await SendAsync(
            HttpMethod.Post,
            $"{BasePath}/{reservationId}/release",
            actor.Token,
            new StockReservationReleaseRequestDto
            {
                Quantity = 7m
            });

        Assert.Equal(
            HttpStatusCode.Conflict,
            secondResponse.StatusCode);

        var savedReservation =
            await GetReservationFromDatabaseAsync(reservationId);

        Assert.Equal(10m, savedReservation.Quantity);
        Assert.Equal(4m, savedReservation.ReleasedQuantity);
        Assert.Equal(6m, savedReservation.RemainingQuantity);

        Assert.Equal(
            StockReservationStatus.PartiallyReleased,
            savedReservation.Status);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(20m, balance.QuantityOnHand);
        Assert.Equal(6m, balance.QuantityReserved);
    }

    [Fact]
    public async Task ReleaseReservation_AlreadyFullyReleased_ReturnsConflict()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 20m);

        var reservationId = await CreateReservationAsync(
            actor.Token,
            stock,
            quantity: 5m);

        using (var firstResponse = await SendAsync(
            HttpMethod.Post,
            $"{BasePath}/{reservationId}/release",
            actor.Token,
            new StockReservationReleaseRequestDto
            {
                Quantity = 5m
            }))
        {
            Assert.Equal(
                HttpStatusCode.OK,
                firstResponse.StatusCode);
        }

        using var secondResponse = await SendAsync(
            HttpMethod.Post,
            $"{BasePath}/{reservationId}/release",
            actor.Token,
            new StockReservationReleaseRequestDto
            {
                Quantity = 1m
            });

        Assert.Equal(
            HttpStatusCode.Conflict,
            secondResponse.StatusCode);

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(20m, balance.QuantityOnHand);
        Assert.Equal(0m, balance.QuantityReserved);
    }

    // ============================================================
    // 7. CONCURRENCY
    // ============================================================

    [Fact]
    public async Task ConcurrentReservations_CannotReserveMoreThanAvailableStock()
    {
        var actor = await CreateActorAsync(UserRoles.STAFF);

        // Available stock = 10.
        var stock = await CreateStockReferencesAsync(
            quantityOnHand: 10m);

        var request1 = CreateRequest(stock, 7m);
        var request2 = CreateRequest(stock, 7m);

        // Both requests attempt to reserve 7 units concurrently.
        var task1 = SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request1);

        var task2 = SendAsync(
            HttpMethod.Post,
            BasePath,
            actor.Token,
            request2);

        var responses = await Task.WhenAll(task1, task2);

        try
        {
            var successCount = responses.Count(
                x => x.StatusCode == HttpStatusCode.Created);

            var conflictCount = responses.Count(
                x => x.StatusCode == HttpStatusCode.Conflict);

            Assert.Equal(1, successCount);
            Assert.Equal(1, conflictCount);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        var balance = await GetInventoryBalanceAsync(
            stock.ProductId,
            stock.LocationId);

        Assert.Equal(10m, balance.QuantityOnHand);
        Assert.Equal(7m, balance.QuantityReserved);
        Assert.Equal(3m, balance.AvailableQuantity);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        var reservations = await db.StockReservations
            .AsNoTracking()
            .Where(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.LocationId)
            .ToListAsync();

        Assert.Single(reservations);
        Assert.Equal(7m, reservations.Single().Quantity);
    }

    // ============================================================
    // TEST DATA HELPERS
    // ============================================================

    private async Task<TestActor> CreateActorAsync(string role)
    {
        if (role is not (
            UserRoles.STAFF or
            UserRoles.MANAGER or
            UserRoles.ADMIN or
            "GUEST"))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        var email =
            $"stock-reservation-{Guid.NewGuid():N}@example.com";

        _createdTestEmails.Add(email);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        var user = new User
        {
            FullName = $"Stock Reservation {role} Test",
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

    private async Task<TestStockReferences> CreateStockReferencesAsync(
        decimal quantityOnHand,
        decimal quantityReserved = 0m,
        string locationType = WarehouseLocationTypes.SELLABLE,
        bool locationActive = true,
        bool warehouseActive = true)
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var warehouseCode = $"RSW-{suffix}";
        var productSku = $"RSSKU-{suffix}";

        _createdWarehouseCodes.Add(warehouseCode);
        _createdProductSkus.Add(productSku);

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        var warehouse = new Warehouse
        {
            Code = warehouseCode,
            Name = $"Stock Reservation Warehouse {suffix}",
            WarehouseType = WarehouseTypes.CENTRAL,
            OwnerBranchId = null,
            IsActive = warehouseActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Warehouses.Add(warehouse);

        await db.SaveChangesAsync();

        var location = new WarehouseLocation
        {
            WarehouseId = warehouse.Id,
            Code = $"RSL-{suffix}",
            Name = $"Stock Reservation Location {suffix}",
            LocationType = locationType,
            IsActive = locationActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        var product = new Product
        {
            Name = $"Stock Reservation Product {suffix}",
            SKU = productSku,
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

        return new TestStockReferences(
            warehouse.Id,
            location.Id,
            product.Id);
    }

    private async Task<int> CreateReservationAsync(
        string token,
        TestStockReferences stock,
        decimal quantity)
    {
        var request = CreateRequest(stock, quantity);

        using var response = await SendAsync(
            HttpMethod.Post,
            BasePath,
            token,
            request);

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Could not create test reservation. " +
            $"Status: {(int)response.StatusCode} {response.StatusCode}. " +
            $"Response: {body}");

        var result =
            JsonSerializer.Deserialize<StockReservationResponseDto>(
                body,
                JsonOptions);

        Assert.NotNull(result);

        return result.Id;
    }

    private static StockReservationCreateRequestDto CreateRequest(
        TestStockReferences stock,
        decimal quantity)
    {
        return new StockReservationCreateRequestDto
        {
            ProductId = stock.ProductId,
            WarehouseLocationId = stock.LocationId,
            Quantity = quantity,
            Reason = "Stock Reservation API integration test",
            Notes = "Created by StockReservationApiTests."
        };
    }

    private async Task<InventoryBalance> GetInventoryBalanceAsync(
        int productId,
        int locationId)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        return await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == productId &&
                x.WarehouseLocationId == locationId);
    }

    private async Task<StockReservation> GetReservationFromDatabaseAsync(
        int reservationId)
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        ValidateTestDatabase(db);

        return await db.StockReservations
            .AsNoTracking()
            .SingleAsync(x => x.Id == reservationId);
    }

    // ============================================================
    // JWT / HTTP HELPERS
    // ============================================================

    private string CreateJwtToken(
        int userId,
        string email,
        string role)
    {
        var configuration = _factory.Services
            .GetRequiredService<IConfiguration>();

        var issuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException(
                "Test JWT issuer is missing.");

        var audience = configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException(
                "Test JWT audience is missing.");

        var encodedSigningKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "Test JWT signing key is missing.");

        var signingKeyBytes =
            Convert.FromBase64String(encodedSigningKey);

        if (signingKeyBytes.Length != 32)
        {
            throw new InvalidOperationException(
                "Test JWT signing key must decode to exactly 32 bytes.");
        }

        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                userId.ToString()),

            new Claim(
                JwtRegisteredClaimNames.Email,
                email),

            new Claim(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(
                ClaimTypes.Name,
                $"Stock Reservation {role} Test"),

            new Claim(
                ClaimTypes.Role,
                role),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(signingKeyBytes);

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now.AddMinutes(-1),
            expires: now.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        string? token = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(
            method,
            path);

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(
                body,
                options: JsonOptions);
        }

        return await _client.SendAsync(request);
    }

    private static void ValidateTestDatabase(AppDbContext db)
    {
        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(
            JsonSerializerDefaults.Web);

        options.Converters.Add(
            new JsonStringEnumConverter());

        return options;
    }

    // ============================================================
    // TEST RECORDS
    // ============================================================

    private sealed record TestActor(
        int UserId,
        string Role,
        string Token);

    private sealed record TestStockReferences(
        int WarehouseId,
        int LocationId,
        int ProductId);
}
