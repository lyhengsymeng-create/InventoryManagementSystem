
using backend.Data;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace backend.Repositories;

public sealed class WarehouseRepository : IWarehouseRepository
{
    private readonly AppDbContext _dbContext;

    public WarehouseRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Warehouse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Warehouses
            .AsNoTracking()
            .Include(warehouse => warehouse.OwnerBranch)
            .OrderBy(warehouse => warehouse.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<Warehouse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Warehouses
            .Include(warehouse => warehouse.OwnerBranch)
            .FirstOrDefaultAsync(
                warehouse => warehouse.Id == id,
                cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        int? excludeWarehouseId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Warehouses
            .AnyAsync(
                warehouse =>
                    warehouse.Code == normalizedCode &&
                    (!excludeWarehouseId.HasValue ||
                     warehouse.Id != excludeWarehouseId.Value),
                cancellationToken);
    }

    public async Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(
                branch => branch.Id == branchId,
                cancellationToken);
    }

    public async Task<bool> HasActiveDependenciesAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        // 1. Active branch assignments
        var hasActiveAssignments =
            await _dbContext.WarehouseBranchAssignments
                .AnyAsync(
                    assignment =>
                        assignment.WarehouseId == warehouseId &&
                        assignment.IsActive,
                    cancellationToken);

        if (hasActiveAssignments)
        {
            return true;
        }

        // 2. Active warehouse locations
        var hasActiveLocations =
            await _dbContext.WarehouseLocations
                .AnyAsync(
                    location =>
                        location.WarehouseId == warehouseId &&
                        location.IsActive,
                    cancellationToken);

        if (hasActiveLocations)
        {
            return true;
        }

        // 3. Remaining inventory, including inventory
        //    stored in inactive locations.
        var hasRemainingInventory =
            await _dbContext.InventoryBalances
                .AnyAsync(
                    balance =>
                        balance.WarehouseLocation.WarehouseId == warehouseId &&
                        (balance.QuantityOnHand != 0m ||
                         balance.QuantityReserved != 0m),
                    cancellationToken);

        return hasRemainingInventory;
    }

    public async Task AddAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Warehouses.AddAsync(
            warehouse,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            if (exception.InnerException is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                postgresException.ConstraintName == "UX_Warehouses_Code")
            {
                throw new WarehouseCodeAlreadyExistsException();
            }

            throw;
        }
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    public async Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        var lockedId = await _dbContext.Database
            .SqlQuery<int>(
                $"""
                SELECT "Id" AS "Value"
                FROM "Branches"
                WHERE "Id" = {branchId}
                FOR UPDATE
                """)
            .FirstOrDefaultAsync(cancellationToken);

        return lockedId != 0;
    }

    public async Task<bool> LockWarehouseForUpdateAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        var lockedId = await _dbContext.Database
            .SqlQuery<int>(
                $"""
                SELECT "Id" AS "Value"
                FROM "Warehouses"
                WHERE "Id" = {warehouseId}
                FOR UPDATE
                """)
            .FirstOrDefaultAsync(cancellationToken);

        return lockedId != 0;
    }

    public async Task ReloadAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Entry(warehouse)
            .ReloadAsync(cancellationToken);
    }
}
