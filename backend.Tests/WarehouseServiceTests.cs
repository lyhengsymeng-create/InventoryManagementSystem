
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Tests;

public class WarehouseServiceTests
{
    [Fact]
    public async Task GetAllAsync_ShouldReturnAllWarehouses()
    {
        // Arrange
        var warehouses = new List<Warehouse>
        {
            new()
            {
                Id = 1,
                Code = "WH-CENTRAL",
                Name = "Central Warehouse",
                WarehouseType = WarehouseTypes.CENTRAL,
                IsActive = true
            },
            new()
            {
                Id = 2,
                Code = "WH-BRANCH",
                Name = "Branch Warehouse",
                WarehouseType = WarehouseTypes.BRANCH,
                OwnerBranchId = 1,
                IsActive = true
            }
        };

        var repository = new FakeWarehouseRepository(warehouses);
        var service = new WarehouseService(repository);

        // Act
        var result = await service.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);

        Assert.Contains(result, x =>
            x.Code == "WH-CENTRAL");

        Assert.Contains(result, x =>
            x.Code == "WH-BRANCH");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnWarehouse_WhenWarehouseExists()
    {
        // Arrange
        var warehouse = new Warehouse
        {
            Id = 1,
            Code = "WH-CENTRAL",
            Name = "Central Warehouse",
            WarehouseType = WarehouseTypes.CENTRAL,
            IsActive = true
        };

        var repository = new FakeWarehouseRepository(
            new List<Warehouse> { warehouse });

        var service = new WarehouseService(repository);

        // Act
        var result = await service.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("WH-CENTRAL", result.Code);
        Assert.Equal("Central Warehouse", result.Name);
        Assert.Equal(WarehouseTypes.CENTRAL, result.WarehouseType);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrow_WhenWarehouseDoesNotExist()
    {
        // Arrange
        var repository = new FakeWarehouseRepository(
            new List<Warehouse>());

        var service = new WarehouseService(repository);

        // Act & Assert
        await Assert.ThrowsAsync<backend.Exceptions.WarehouseNotFoundException>(
            () => service.GetByIdAsync(999));
    }
}

internal sealed class FakeWarehouseRepository : IWarehouseRepository
{
    private readonly List<Warehouse> _warehouses;

    public FakeWarehouseRepository(List<Warehouse> warehouses)
    {
        _warehouses = warehouses;
    }

    public Task<IReadOnlyList<Warehouse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Warehouse> result = _warehouses
            .OrderBy(x => x.Code)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<Warehouse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _warehouses.FirstOrDefault(x => x.Id == id));
    }

    public Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        int? excludeWarehouseId = null,
        CancellationToken cancellationToken = default)
    {
        var exists = _warehouses.Any(x =>
            x.Code == normalizedCode &&
            x.Id != excludeWarehouseId);

        return Task.FromResult(exists);
    }

    public Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Branch?>(null);
    }

    public Task<bool> HasActiveDependenciesAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public Task AddAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default)
    {
        warehouse.Id = _warehouses.Count == 0
            ? 1
            : _warehouses.Max(x => x.Id) + 1;

        _warehouses.Add(warehouse);

        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException(
            "Transactions are not required by the current read-only tests.");
    }

    public Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }

    public Task<bool> LockWarehouseForUpdateAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }

    public Task ReloadAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
