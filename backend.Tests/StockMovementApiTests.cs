using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using backend.Data;
using backend.Models;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;
using Microsoft.Extensions.Configuration;
using backend.DTOs.StockMovements;
using System.Text.Json;

namespace backend.Tests;

[Collection("Product Database Tests")]
public sealed class StockMovementApiTests :
    IClassFixture<CustomWebApplicationFactory>,
    IAsyncLifetime
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private readonly HashSet<string> _createdTestEmails =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _createdWarehouseCodes =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _createdProductSkus =
        new(StringComparer.OrdinalIgnoreCase);

    public StockMovementApiTests(
        CustomWebApplicationFactory factory)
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
        if (_createdTestEmails.Count == 0 &&
            _createdWarehouseCodes.Count == 0 &&
            _createdProductSkus.Count == 0)
        {
            return;
        }

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Never run cleanup against a database other than the integration DB.
        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var userIds = await db.Users
            .Where(user => _createdTestEmails.Contains(user.Email))
            .Select(user => user.Id)
            .ToListAsync();

        var movementIds = await db.StockMovements
      .Where(movement =>
         userIds.Contains(movement.CreatedByUserId) ||
         (movement.PostedByUserId.HasValue &&
          userIds.Contains(movement.PostedByUserId.Value)))
      .Select(movement => movement.Id)
      .ToListAsync();

        // Find Reversal movements that reference movements
        // created or posted by this test's actors.
        var reversalMovementIds = await db.StockMovements
            .Where(movement =>
                movement.ReversalOfMovementId.HasValue &&
                movementIds.Contains(
                    movement.ReversalOfMovementId.Value))
            .Select(movement => movement.Id)
            .ToListAsync();

        // Delete items belonging to both parent and reversal movements.
        var allMovementIds = movementIds
            .Concat(reversalMovementIds)
            .Distinct()
            .ToList();

        if (allMovementIds.Count > 0)
        {
            await db.StockMovementItems
                .Where(item =>
                    allMovementIds.Contains(item.StockMovementId))
                .ExecuteDeleteAsync();

            // Delete Reversal children first to avoid self-reference FK errors.
            if (reversalMovementIds.Count > 0)
            {
                await db.StockMovements
                    .Where(movement =>
                        reversalMovementIds.Contains(movement.Id))
                    .ExecuteDeleteAsync();
            }

            // Delete the original movements after their Reversal children.
            await db.StockMovements
                .Where(movement => movementIds.Contains(movement.Id))
                .ExecuteDeleteAsync();
        }
        // Find only warehouses and products created by this test class.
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

        // Remove balances before deleting their products or locations.
        await db.InventoryBalances
            .Where(x =>
                productIds.Contains(x.ProductId) ||
                locationIds.Contains(x.WarehouseLocationId))
            .ExecuteDeleteAsync();

        // Remove locations before warehouses.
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

        // Remove products created by this test class.
        if (productIds.Count > 0)
        {
            await db.Products
                .Where(x => productIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

        // Remove test users after their movements have been deleted.
        if (userIds.Count > 0)
        {
            await db.Users
                .Where(x => userIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }

    }

    [Theory]
    [InlineData("GET", "/api/stock-movements")]
    [InlineData("GET", "/api/stock-movements/2147483647")]
    [InlineData("POST", "/api/stock-movements")]
    [InlineData("PUT", "/api/stock-movements/2147483647")]
    [InlineData("POST", "/api/stock-movements/2147483647/post")]
    [InlineData("POST", "/api/stock-movements/2147483647/cancel")]
    [InlineData("POST", "/api/stock-movements/2147483647/reverse")]
    [InlineData("POST", "/api/stock-movements/2147483647/dispatch")]
    [InlineData("POST", "/api/stock-movements/2147483647/receive")]
    public async Task StockMovements_WithoutToken_ReturnsUnauthorized(
    string method,
    string path)
    {
        using var response = await SendAsync(
            new HttpMethod(method),
            path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task Staff_PostMovement_ReturnsForbidden()
    {
        var staff = await CreateActorAsync(UserRoles.STAFF);

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/stock-movements/2147483647/post",
            staff.Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_DispatchMovement_ReturnsForbidden()
    {
        var staff = await CreateActorAsync(UserRoles.STAFF);

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/stock-movements/2147483647/dispatch",
            staff.Token,
            new DispatchStockMovementRequestDto
            {
                Items = new List<DispatchStockMovementItemRequestDto>
                {
                new()
                {
                    StockMovementItemId = 1,
                    Quantity = 1m
                }
                }
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_ReverseMovement_ReturnsForbidden()
    {
        var staff = await CreateActorAsync(UserRoles.STAFF);

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/stock-movements/2147483647/reverse",
            staff.Token,
            new
            {
                reason = "Authorization integration test",
                notes = "STAFF must not reverse movements."
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ============================================================
    // 3. DRAFT OWNERSHIP (404)
    // ============================================================

    [Fact]
    public async Task Staff_CannotViewAnotherUsersDraft_ReturnsNotFound()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var otherStaff = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockReferencesAsync();

        var movementId = await CreateDraftMovementAsync(
            owner.UserId,
            stock);

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/stock-movements/{movementId}",
            otherStaff.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotUpdateAnotherUsersDraft_ReturnsNotFound()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var otherStaff = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockReferencesAsync();

        var movementId = await CreateDraftMovementAsync(
            owner.UserId,
            stock);

        var updateRequest = CreateOpeningStockRequest(stock);

        using var response = await SendAsync(
            HttpMethod.Put,
            $"/api/stock-movements/{movementId}",
            otherStaff.Token,
            updateRequest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotCancelAnotherUsersDraft_ReturnsNotFound()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var otherStaff = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockReferencesAsync();

        var movementId = await CreateDraftMovementAsync(
            owner.UserId,
            stock);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/cancel",
            otherStaff.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        // Confirm the original Draft remains unchanged.
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var movement = await db.StockMovements
            .AsNoTracking()
            .SingleAsync(item => item.Id == movementId);

        Assert.Equal(StockMovementStatus.Draft, movement.Status);
        Assert.Equal(owner.UserId, movement.CreatedByUserId);
    }

    [Fact]
    public async Task Staff_CanViewOwnDraft_ReturnsOk()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var stock = await CreateStockReferencesAsync();

        var movementId = await CreateDraftMovementAsync(
            owner.UserId,
            stock);

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/stock-movements/{movementId}",
            owner.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ============================================================
    // 4. MANAGER / ADMIN ACCESS
    // ============================================================

    [Fact]
    public async Task ManagerAndAdmin_CanViewAndManageAnotherUsersDraft()
    {
        var owner = await CreateActorAsync(UserRoles.STAFF);
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var admin = await CreateActorAsync(UserRoles.ADMIN);
        var stock = await CreateStockReferencesAsync();

        var movementId = await CreateDraftMovementAsync(
            owner.UserId,
            stock);

        // Both elevated roles can view another user's Draft.
        using (var managerGet = await SendAsync(
            HttpMethod.Get,
            $"/api/stock-movements/{movementId}",
            manager.Token))
        {
            Assert.Equal(HttpStatusCode.OK, managerGet.StatusCode);
        }

        using (var adminGet = await SendAsync(
            HttpMethod.Get,
            $"/api/stock-movements/{movementId}",
            admin.Token))
        {
            Assert.Equal(HttpStatusCode.OK, adminGet.StatusCode);
        }

        // MANAGER can update another user's Draft.
        using (var managerUpdate = await SendAsync(
    HttpMethod.Put,
    $"/api/stock-movements/{movementId}",
    manager.Token,
    CreateOpeningStockRequest(stock, reason: "Updated by manager")))
        {
            var responseBody = await managerUpdate.Content.ReadAsStringAsync();

            Assert.True(
                managerUpdate.StatusCode == HttpStatusCode.OK,
                $"Expected OK but got {(int)managerUpdate.StatusCode} " +
                $"{managerUpdate.StatusCode}. Response: {responseBody}");
        }

        // ADMIN can cancel another user's Draft.
        using (var adminCancel = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/cancel",
            admin.Token))
        {
            Assert.Equal(HttpStatusCode.NoContent, adminCancel.StatusCode);
        }

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .SingleAsync(item => item.Id == movementId);

        Assert.Equal(StockMovementStatus.Cancelled, savedMovement.Status);
        Assert.Equal(owner.UserId, savedMovement.CreatedByUserId);
    }

    [Theory]
    [InlineData(UserRoles.MANAGER)]
    [InlineData(UserRoles.ADMIN)]
    public async Task ManagerAndAdmin_PostPolicyAllowsRequest(
        string role)
    {
        var actor = await CreateActorAsync(role);

        // The ID deliberately does not exist. 404 proves the request passed
        // authorization and reached the service; 403 would mean policy failure.
        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/stock-movements/2147483647/post",
            actor.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(UserRoles.MANAGER)]
    [InlineData(UserRoles.ADMIN)]
    public async Task ManagerAndAdmin_ReversePolicyAllowsRequest(
        string role)
    {
        var actor = await CreateActorAsync(role);

        // The ID deliberately does not exist. 404 proves the request passed
        // authorization and reached the service; 403 would mean policy failure.
        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/stock-movements/2147483647/reverse",
            actor.Token,
            new
            {
                reason = "Authorization integration test",
                notes = "Policy access only; no real movement is reversed."
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Manager_DispatchesPartialTransfer_UpdatesSourceInventory()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 20m);

        var request = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 4m
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/dispatch",
            manager.Token,
            request);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected OK but got {(int)response.StatusCode} " +
            $"{response.StatusCode}. Response: {responseBody}");

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        var savedItem = savedMovement.Items.Single();

        Assert.Equal(
            StockMovementStatus.PartiallyDispatched,
            savedMovement.Status);

        Assert.Equal(10m, savedItem.Quantity);
        Assert.Equal(4m, savedItem.DispatchedQuantity);
        Assert.Equal(0m, savedItem.ReceivedQuantity);

        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        Assert.Equal(16m, sourceBalance.QuantityOnHand);

        var destinationBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.DestinationLocationId);

        Assert.Null(destinationBalance);
    }

    [Fact]
    public async Task Manager_DispatchExceedingPlannedQuantity_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 20m);

        var request = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 11m
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/dispatch",
            manager.Token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        Assert.Equal(StockMovementStatus.Draft, savedMovement.Status);
        Assert.Equal(0m, savedMovement.Items.Single().DispatchedQuantity);

        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        Assert.Equal(20m, sourceBalance.QuantityOnHand);
    }

    [Fact]
    public async Task Manager_DispatchWithInsufficientSourceStock_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 3m);

        var request = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 4m
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/dispatch",
            manager.Token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        Assert.Equal(StockMovementStatus.Draft, savedMovement.Status);
        Assert.Equal(0m, savedMovement.Items.Single().DispatchedQuantity);

        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        Assert.Equal(3m, sourceBalance.QuantityOnHand);
    }

    [Fact]
    public async Task Manager_DispatchNonTransferMovement_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateStockReferencesAsync();

        // This helper creates an OpeningStock movement, not Transfer.
        var movementId = await CreateDraftMovementAsync(
            manager.UserId,
            stock);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var movementItemId = await db.StockMovementItems
            .Where(x => x.StockMovementId == movementId)
            .Select(x => x.Id)
            .SingleAsync();

        var request = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = movementItemId,
                Quantity = 1m
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/dispatch",
            manager.Token,
            request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .SingleAsync(x => x.Id == movementId);

        Assert.Equal(
            StockMovementType.OpeningStock,
            savedMovement.MovementType);

        Assert.Equal(
            StockMovementStatus.Draft,
            savedMovement.Status);
    }

    [Fact]
    public async Task Manager_ReceivesPartialTransfer_UpdatesDestinationInventoryOnly()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 20m);

        // Dispatch 6 units first.
        var dispatchRequest = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 6m
            }
        }
        };

        using (var dispatchResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/dispatch",
            manager.Token,
            dispatchRequest))
        {
            var body = await dispatchResponse.Content.ReadAsStringAsync();

            Assert.True(
                dispatchResponse.StatusCode == HttpStatusCode.OK,
                $"Dispatch failed: {(int)dispatchResponse.StatusCode}. {body}");
        }

        // Receive only 4 of the 6 dispatched units.
        var receiveRequest = new ReceiveStockMovementRequestDto
        {
            Items = new List<ReceiveStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 4m
            }
        }
        };

        using var receiveResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/receive",
            manager.Token,
            receiveRequest);

        var responseBody = await receiveResponse.Content.ReadAsStringAsync();

        Assert.True(
            receiveResponse.StatusCode == HttpStatusCode.OK,
            $"Expected OK but got {(int)receiveResponse.StatusCode}. " +
            $"Response: {responseBody}");

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        var savedItem = savedMovement.Items.Single();

        Assert.Equal(
            StockMovementStatus.PartiallyReceived,
            savedMovement.Status);

        Assert.Equal(10m, savedItem.Quantity);
        Assert.Equal(6m, savedItem.DispatchedQuantity);
        Assert.Equal(4m, savedItem.ReceivedQuantity);

        // Source was reduced only during Dispatch.
        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        Assert.Equal(14m, sourceBalance.QuantityOnHand);

        // Destination increases only by the received quantity.
        var destinationBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.DestinationLocationId);

        Assert.Equal(4m, destinationBalance.QuantityOnHand);

        Assert.Null(savedMovement.PostedAtUtc);
        Assert.Null(savedMovement.PostedByUserId);
    }

    [Fact]
    public async Task Manager_FullyReceivesTransfer_SetsPostedAuditFields()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 20m);

        var dispatchRequest = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 10m
            }
        }
        };

        using (var dispatchResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/dispatch",
            manager.Token,
            dispatchRequest))
        {
            var body = await dispatchResponse.Content.ReadAsStringAsync();

            Assert.True(
                dispatchResponse.StatusCode == HttpStatusCode.OK,
                $"Dispatch failed: {(int)dispatchResponse.StatusCode}. {body}");
        }

        var receiveRequest = new ReceiveStockMovementRequestDto
        {
            Items = new List<ReceiveStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 10m
            }
        }
        };

        using var receiveResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/receive",
            manager.Token,
            receiveRequest);

        var responseBody = await receiveResponse.Content.ReadAsStringAsync();

        Assert.True(
            receiveResponse.StatusCode == HttpStatusCode.OK,
            $"Expected OK but got {(int)receiveResponse.StatusCode}. " +
            $"Response: {responseBody}");

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        var savedItem = savedMovement.Items.Single();

        Assert.Equal(StockMovementStatus.Posted, savedMovement.Status);
        Assert.Equal(manager.UserId, savedMovement.PostedByUserId);
        Assert.NotNull(savedMovement.PostedAtUtc);

        Assert.Equal(10m, savedItem.Quantity);
        Assert.Equal(10m, savedItem.DispatchedQuantity);
        Assert.Equal(10m, savedItem.ReceivedQuantity);

        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        var destinationBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.DestinationLocationId);

        // Source: 20 - 10 dispatched = 10.
        Assert.Equal(10m, sourceBalance.QuantityOnHand);

        // Destination: 10 received.
        Assert.Equal(10m, destinationBalance.QuantityOnHand);
    }

    [Fact]
    public async Task Manager_ReceiveExceedingOutstandingQuantity_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 20m);

        var dispatchRequest = new DispatchStockMovementRequestDto
        {
            Items = new List<DispatchStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 4m
            }
        }
        };

        using (var dispatchResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/dispatch",
            manager.Token,
            dispatchRequest))
        {
            Assert.Equal(HttpStatusCode.OK, dispatchResponse.StatusCode);
        }

        // Outstanding = 4 dispatched - 0 received = 4.
        // Attempting to receive 5 must fail.
        var receiveRequest = new ReceiveStockMovementRequestDto
        {
            Items = new List<ReceiveStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 5m
            }
        }
        };

        using var receiveResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/receive",
            manager.Token,
            receiveRequest);

        Assert.Equal(HttpStatusCode.Conflict, receiveResponse.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        Assert.Equal(
            StockMovementStatus.PartiallyDispatched,
            savedMovement.Status);

        Assert.Equal(4m, savedMovement.Items.Single().DispatchedQuantity);
        Assert.Equal(0m, savedMovement.Items.Single().ReceivedQuantity);

        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        Assert.Equal(16m, sourceBalance.QuantityOnHand);

        var destinationBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.DestinationLocationId);

        Assert.Null(destinationBalance);
    }

    [Fact]
    public async Task Manager_ReceiveBeforeDispatch_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateTransferStockReferencesAsync();

        var transfer = await CreateTransferMovementAsync(
            manager.UserId,
            stock,
            plannedQuantity: 10m,
            initialSourceStock: 20m);

        var receiveRequest = new ReceiveStockMovementRequestDto
        {
            Items = new List<ReceiveStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = transfer.MovementItemId,
                Quantity = 1m
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{transfer.MovementId}/receive",
            manager.Token,
            receiveRequest);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleAsync(x => x.Id == transfer.MovementId);

        Assert.Equal(StockMovementStatus.Draft, savedMovement.Status);
        Assert.Equal(0m, savedMovement.Items.Single().DispatchedQuantity);
        Assert.Equal(0m, savedMovement.Items.Single().ReceivedQuantity);

        var sourceBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.SourceLocationId);

        Assert.Equal(20m, sourceBalance.QuantityOnHand);

        var destinationBalance = await db.InventoryBalances
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.ProductId == stock.ProductId &&
                x.WarehouseLocationId == stock.DestinationLocationId);

        Assert.Null(destinationBalance);
    }

    [Fact]
    public async Task Manager_ReceiveNonTransferMovement_ReturnsConflict()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateStockReferencesAsync();

        var movementId = await CreateDraftMovementAsync(
            manager.UserId,
            stock);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var movementItemId = await db.StockMovementItems
            .Where(x => x.StockMovementId == movementId)
            .Select(x => x.Id)
            .SingleAsync();

        var receiveRequest = new ReceiveStockMovementRequestDto
        {
            Items = new List<ReceiveStockMovementItemRequestDto>
        {
            new()
            {
                StockMovementItemId = movementItemId,
                Quantity = 1m
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/receive",
            manager.Token,
            receiveRequest);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var savedMovement = await db.StockMovements
            .AsNoTracking()
            .SingleAsync(x => x.Id == movementId);

        Assert.Equal(
            StockMovementType.OpeningStock,
            savedMovement.MovementType);

        Assert.Equal(
            StockMovementStatus.Draft,
            savedMovement.Status);
    }

    [Fact]
    public async Task Manager_PostsSellableToDamagedConditionTransfer_UpdatesInventoryBalances()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateConditionTransferStockReferencesAsync();

        await SeedInventoryBalanceAsync(
            stock, stock.SellableLocationId, 10m, 0m);

        await SeedInventoryBalanceAsync(
            stock, stock.DamagedLocationId, 0m, 0m);

        var movementId = await CreateConditionTransferDraftAsync(
            manager.Token,
            stock,
            stock.SellableLocationId,
            stock.DamagedLocationId,
            4m);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/post",
            manager.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync<StockMovementResponseDto>(
                RequestJsonOptions);

        Assert.NotNull(result);
        Assert.Equal(StockMovementStatus.Posted, result.Status);

        Assert.Equal(
            6m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.SellableLocationId));

        Assert.Equal(
            4m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.DamagedLocationId));
    }

    [Fact]
    public async Task Manager_PostsDamagedToQuarantineConditionTransfer_UpdatesInventoryBalances()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateConditionTransferStockReferencesAsync();

        await SeedInventoryBalanceAsync(
            stock, stock.DamagedLocationId, 10m, 0m);

        await SeedInventoryBalanceAsync(
            stock, stock.QuarantineLocationId, 0m, 0m);

        var movementId = await CreateConditionTransferDraftAsync(
            manager.Token,
            stock,
            stock.DamagedLocationId,
            stock.QuarantineLocationId,
            4m);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/post",
            manager.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync<StockMovementResponseDto>(
                RequestJsonOptions);

        Assert.NotNull(result);
        Assert.Equal(StockMovementStatus.Posted, result.Status);

        Assert.Equal(
            6m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.DamagedLocationId));

        Assert.Equal(
            4m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.QuarantineLocationId));
    }

    [Fact]
    public async Task Manager_ReversesPostedConditionTransfer_RestoresInventoryBalances()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateConditionTransferStockReferencesAsync();

        await SeedInventoryBalanceAsync(
            stock, stock.SellableLocationId, 10m, 0m);

        await SeedInventoryBalanceAsync(
            stock, stock.DamagedLocationId, 0m, 0m);

        var movementId = await CreateConditionTransferDraftAsync(
            manager.Token,
            stock,
            stock.SellableLocationId,
            stock.DamagedLocationId,
            4m);

        using var postResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/post",
            manager.Token);

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);

        Assert.Equal(
            6m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.SellableLocationId));

        Assert.Equal(
            4m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.DamagedLocationId));

        var reverseRequest = new ReverseStockMovementRequestDto
        {
            Reason = "Integration test reversal",
            Notes = "Restore original stock condition."
        };

        using var reverseResponse = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/reverse",
            manager.Token,
            reverseRequest);

        Assert.Equal(HttpStatusCode.OK, reverseResponse.StatusCode);

        var reversal =
            await reverseResponse.Content.ReadFromJsonAsync<StockMovementResponseDto>(
                RequestJsonOptions);

        Assert.NotNull(reversal);
        Assert.Equal(StockMovementType.Reversal, reversal.MovementType);
        Assert.Equal(StockMovementStatus.Posted, reversal.Status);
        Assert.Equal(movementId, reversal.ReversalOfMovementId);

        Assert.Equal(
            10m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.SellableLocationId));

        Assert.Equal(
            0m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.DamagedLocationId));
    }

    [Fact]
    public async Task Manager_CannotTransferMoreThanAvailableStock_WhenQuantityIsReserved()
    {
        var manager = await CreateActorAsync(UserRoles.MANAGER);
        var stock = await CreateConditionTransferStockReferencesAsync();

        await SeedInventoryBalanceAsync(
            stock, stock.SellableLocationId, 10m, 7m);

        await SeedInventoryBalanceAsync(
            stock, stock.DamagedLocationId, 0m, 0m);

        var movementId = await CreateConditionTransferDraftAsync(
            manager.Token,
            stock,
            stock.SellableLocationId,
            stock.DamagedLocationId,
            4m);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/stock-movements/{movementId}/post",
            manager.Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // Source stock must remain unchanged.
        Assert.Equal(
            10m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.SellableLocationId));

        Assert.Equal(
            7m,
            await GetReservedQuantityAsync(
                stock.ProductId, stock.SellableLocationId));

        // Destination stock must remain unchanged.
        Assert.Equal(
            0m,
            await GetInventoryQuantityAsync(
                stock.ProductId, stock.DamagedLocationId));

        // Failed posting must not change the movement status.
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var movement = await db.StockMovements
            .AsNoTracking()
            .SingleAsync(x => x.Id == movementId);

        Assert.Equal(StockMovementStatus.Draft, movement.Status);
    }

    // TEST DATA HELPERS

    private async Task<TestConditionTransferStockReferences>
        CreateConditionTransferStockReferencesAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var warehouseCode = $"CT-{suffix}";
        var productSku = $"CTSKU-{suffix}";

        _createdWarehouseCodes.Add(warehouseCode);
        _createdProductSkus.Add(productSku);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var warehouse = new Warehouse
        {
            Code = warehouseCode,
            Name = $"Condition Transfer Warehouse {suffix}",
            WarehouseType = WarehouseTypes.CENTRAL,
            OwnerBranchId = null,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Warehouses.Add(warehouse);
        await db.SaveChangesAsync();

        var sellableLocation = new WarehouseLocation
        {
            WarehouseId = warehouse.Id,
            Code = $"SELL-{suffix}",
            Name = $"Sellable Location {suffix}",
            LocationType = WarehouseLocationTypes.SELLABLE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var damagedLocation = new WarehouseLocation
        {
            WarehouseId = warehouse.Id,
            Code = $"DAM-{suffix}",
            Name = $"Damaged Location {suffix}",
            LocationType = WarehouseLocationTypes.DAMAGED,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var quarantineLocation = new WarehouseLocation
        {
            WarehouseId = warehouse.Id,
            Code = $"QUA-{suffix}",
            Name = $"Quarantine Location {suffix}",
            LocationType = WarehouseLocationTypes.QUARANTINE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var product = new Product
        {
            Name = $"Condition Transfer Product {suffix}",
            SKU = productSku,
            UnitPrice = 10m,
            Quantity = 0,
            CategoryId = null
        };

        db.WarehouseLocations.AddRange(
            sellableLocation,
            damagedLocation,
            quarantineLocation);

        db.Products.Add(product);

        await db.SaveChangesAsync();

        return new TestConditionTransferStockReferences(
            warehouse.Id,
            sellableLocation.Id,
            damagedLocation.Id,
            quarantineLocation.Id,
            product.Id);
    }

    private async Task SeedInventoryBalanceAsync(
        TestConditionTransferStockReferences stock,
        int locationId,
        decimal quantityOnHand,
        decimal quantityReserved)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        db.InventoryBalances.Add(new InventoryBalance
        {
            ProductId = stock.ProductId,
            WarehouseLocationId = locationId,
            QuantityOnHand = quantityOnHand,
            QuantityReserved = quantityReserved,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }

    private async Task<int> CreateConditionTransferDraftAsync(
        string token,
        TestConditionTransferStockReferences stock,
        int sourceLocationId,
        int destinationLocationId,
        decimal quantity)
    {
        var request = new StockMovementDraftRequestDto
        {
            MovementType = StockMovementType.StockConditionTransfer,
            SourceWarehouseId = stock.WarehouseId,
            DestinationWarehouseId = stock.WarehouseId,
            Reason = "Stock condition transfer integration test",
            Notes = "Created by StockMovementApiTests.",
            Items = new List<StockMovementItemRequestDto>
        {
            new()
            {
                ProductId = stock.ProductId,
                SourceLocationId = sourceLocationId,
                DestinationLocationId = destinationLocationId,
                Quantity = quantity
            }
        }
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/stock-movements",
            token,
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result =
            await response.Content.ReadFromJsonAsync<StockMovementResponseDto>(
                RequestJsonOptions);

        Assert.NotNull(result);
        Assert.Equal(StockMovementType.StockConditionTransfer, result.MovementType);
        Assert.Equal(StockMovementStatus.Draft, result.Status);

        return result.Id;
    }

    private async Task<decimal> GetInventoryQuantityAsync(
        int productId,
        int locationId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        return await db.InventoryBalances
            .AsNoTracking()
            .Where(x =>
                x.ProductId == productId &&
                x.WarehouseLocationId == locationId)
            .Select(x => x.QuantityOnHand)
            .SingleAsync();
    }

    private async Task<decimal> GetReservedQuantityAsync(
        int productId,
        int locationId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        return await db.InventoryBalances
            .AsNoTracking()
            .Where(x =>
                x.ProductId == productId &&
                x.WarehouseLocationId == locationId)
            .Select(x => x.QuantityReserved)
            .SingleAsync();
    }


    private async Task<TestActor> CreateActorAsync(string role)
    {
        if (role is not (UserRoles.STAFF or UserRoles.MANAGER or UserRoles.ADMIN))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        var email = $"stock-movement-{Guid.NewGuid():N}@example.com";
        _createdTestEmails.Add(email);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var user = new User
        {
            FullName = $"Stock Movement {role} Test",
            Email = email,
            // This test user authenticates with a signed test JWT only.
            // PasswordHash is not used by these API tests.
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

    private async Task<TestStockReferences> CreateStockReferencesAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var warehouseCode = $"W-{suffix}";
        var productSku = $"SKU-{suffix}";

        _createdWarehouseCodes.Add(warehouseCode);
        _createdProductSkus.Add(productSku);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var warehouse = new Warehouse
        {
            Code = warehouseCode,
            Name = $"Stock Movement Test Warehouse {suffix}",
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
            Code = $"L-{suffix}",
            Name = $"Stock Movement Test Location {suffix}",
            LocationType = WarehouseLocationTypes.SELLABLE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var product = new Product
        {
            Name = $"Stock Movement Test Product {suffix}",
            SKU = productSku,
            UnitPrice = 10m,
            Quantity = 0,
            CategoryId = null
        };

        db.WarehouseLocations.Add(location);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        return new TestStockReferences(
            warehouse.Id,
            location.Id,
            product.Id);
    }

    private async Task<TestTransferStockReferences>
    CreateTransferStockReferencesAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var sourceWarehouseCode = $"WS-{suffix}";
        var destinationWarehouseCode = $"WD-{suffix}";
        var productSku = $"TSKU-{suffix}";

        _createdWarehouseCodes.Add(sourceWarehouseCode);
        _createdWarehouseCodes.Add(destinationWarehouseCode);
        _createdProductSkus.Add(productSku);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var sourceWarehouse = new Warehouse
        {
            Code = sourceWarehouseCode,
            Name = $"Transfer Source {suffix}",
            WarehouseType = WarehouseTypes.CENTRAL,
            OwnerBranchId = null,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var destinationWarehouse = new Warehouse
        {
            Code = destinationWarehouseCode,
            Name = $"Transfer Destination {suffix}",
            WarehouseType = WarehouseTypes.CENTRAL,
            OwnerBranchId = null,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Warehouses.AddRange(sourceWarehouse, destinationWarehouse);
        await db.SaveChangesAsync();

        var sourceLocation = new WarehouseLocation
        {
            WarehouseId = sourceWarehouse.Id,
            Code = $"SL-{suffix}",
            Name = $"Source Location {suffix}",
            LocationType = WarehouseLocationTypes.SELLABLE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var destinationLocation = new WarehouseLocation
        {
            WarehouseId = destinationWarehouse.Id,
            Code = $"DL-{suffix}",
            Name = $"Destination Location {suffix}",
            LocationType = WarehouseLocationTypes.SELLABLE,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var product = new Product
        {
            Name = $"Transfer Test Product {suffix}",
            SKU = productSku,
            UnitPrice = 10m,
            Quantity = 0,
            CategoryId = null
        };

        db.WarehouseLocations.AddRange(
            sourceLocation,
            destinationLocation);

        db.Products.Add(product);

        await db.SaveChangesAsync();

        return new TestTransferStockReferences(
            sourceWarehouse.Id,
            destinationWarehouse.Id,
            sourceLocation.Id,
            destinationLocation.Id,
            product.Id);
    }

    private async Task<TestTransferMovement>
    CreateTransferMovementAsync(
        int ownerUserId,
        TestTransferStockReferences stock,
        decimal plannedQuantity,
        decimal initialSourceStock)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var movement = new StockMovement
        {
            ReferenceNumber =
                $"TEST-{Guid.NewGuid().ToString("N")[..16]}",

            MovementType = StockMovementType.Transfer,
            Status = StockMovementStatus.Draft,

            SourceWarehouseId = stock.SourceWarehouseId,
            DestinationWarehouseId = stock.DestinationWarehouseId,

            Reason = "Dispatch integration test",
            Notes = "Seeded Transfer for Dispatch API test.",

            CreatedByUserId = ownerUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        movement.Items.Add(new StockMovementItem
        {
            ProductId = stock.ProductId,
            SourceLocationId = stock.SourceLocationId,
            DestinationLocationId = stock.DestinationLocationId,
            Quantity = plannedQuantity,
            DispatchedQuantity = 0m,
            ReceivedQuantity = 0m
        });

        db.StockMovements.Add(movement);

        db.InventoryBalances.Add(new InventoryBalance
        {
            ProductId = stock.ProductId,
            WarehouseLocationId = stock.SourceLocationId,
            QuantityOnHand = initialSourceStock,
            QuantityReserved = 0m,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        return new TestTransferMovement(
            movement.Id,
            movement.Items.Single().Id);
    }

    private async Task<int> CreateDraftMovementAsync(
        int ownerUserId,
        TestStockReferences stock)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        TestDatabaseSafety.Validate(db.Database.GetConnectionString());

        Assert.Equal(
            TestDatabaseName,
            db.Database.GetDbConnection().Database);

        var movement = new StockMovement
        {
            ReferenceNumber =
                $"TEST-{Guid.NewGuid().ToString("N")[..16]}",
            MovementType = StockMovementType.OpeningStock,
            Status = StockMovementStatus.Draft,
            SourceWarehouseId = null,
            DestinationWarehouseId = stock.WarehouseId,
            Reason = "Authorization integration test",
            Notes = "Seeded Draft for API authorization tests.",
            CreatedByUserId = ownerUserId,
            PostedByUserId = null,
            CreatedAtUtc = DateTime.UtcNow,
            PostedAtUtc = null
        };

        movement.Items.Add(new StockMovementItem
        {
            ProductId = stock.ProductId,
            SourceLocationId = null,
            DestinationLocationId = stock.LocationId,
            Quantity = 1m
        });

        db.StockMovements.Add(movement);
        await db.SaveChangesAsync();

        return movement.Id;
    }

    private static StockMovementDraftRequestDto CreateOpeningStockRequest(
    TestStockReferences stock,
    string reason = "Updated by integration test")
    {
        return new StockMovementDraftRequestDto
        {
            MovementType = StockMovementType.OpeningStock,

            SourceWarehouseId = null,

            DestinationWarehouseId = stock.WarehouseId,

            Reason = reason,

            Notes = "Valid request body for Draft update.",

            Items = new List<StockMovementItemRequestDto>
        {
            new()
            {
                ProductId = stock.ProductId,

                SourceLocationId = null,

                DestinationLocationId = stock.LocationId,

                Quantity = 1m
            }
        }
        };
    }

    private string CreateJwtToken(
     int userId,
     string email,
     string role)
    {
        // Read JWT configuration from the same test host
        // configured by CustomWebApplicationFactory.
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

        byte[] signingKeyBytes;

        try
        {
            signingKeyBytes = Convert.FromBase64String(
                encodedSigningKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Test JWT signing key must be valid Base64.",
                exception);
        }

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
            $"Stock Movement {role} Test"),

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

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        string? token = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body,
            options: RequestJsonOptions);
        }

        return await _client.SendAsync(request);
    }

    private sealed record TestActor(
        int UserId,
        string Role,
        string Token);

    private sealed record TestStockReferences(
        int WarehouseId,
        int LocationId,
        int ProductId);

    private sealed record TestTransferStockReferences(
    int SourceWarehouseId,
    int DestinationWarehouseId,
    int SourceLocationId,
    int DestinationLocationId,
    int ProductId);

    private sealed record TestTransferMovement(
        int MovementId,
        int MovementItemId);


    private sealed record TestConditionTransferStockReferences(
        int WarehouseId,
        int SellableLocationId,
        int DamagedLocationId,
        int QuarantineLocationId,
        int ProductId);

    private static readonly JsonSerializerOptions RequestJsonOptions =
        new(JsonSerializerDefaults.Web);
}