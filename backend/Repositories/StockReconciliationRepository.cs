
using backend.Data;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories;

public sealed class StockReconciliationRepository
    : IStockReconciliationRepository
{
    private readonly AppDbContext _dbContext;

    public StockReconciliationRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        _dbContext = dbContext;
    }

    public async Task<WarehouseLocation?> GetWarehouseLocationByIdAsync(
        int locationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseLocations
            .AsNoTracking()
            .Include(location => location.Warehouse)
            .FirstOrDefaultAsync(
                location => location.Id == locationId,
                cancellationToken);
    }

    public async Task<WarehouseLocation?> LockWarehouseLocationForUpdateAsync(
        int locationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseLocations
            .FromSqlInterpolated($"""
                SELECT *
                FROM "WarehouseLocations"
                WHERE "Id" = {locationId}
                FOR UPDATE
                """)
            .Include(location => location.Warehouse)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<InventoryBalance>> GetInventoryBalancesByLocationIdAsync(
        int locationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.InventoryBalances
            .AsNoTracking()
            .Where(balance =>
                balance.WarehouseLocationId == locationId)
            .Include(balance => balance.Product)
            .OrderBy(balance => balance.ProductId)
            .ToListAsync(cancellationToken);
    }

    public async Task<StockReconciliation?> GetByIdAsync(
        int reconciliationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockReconciliations
            .AsNoTracking()
            .AsSplitQuery()
            .Include(reconciliation => reconciliation.WarehouseLocation)
                .ThenInclude(location => location.Warehouse)
            .Include(reconciliation => reconciliation.CreatedByUser)
            .Include(reconciliation => reconciliation.PostedByUser)
            .Include(reconciliation => reconciliation.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(
                reconciliation => reconciliation.Id == reconciliationId,
                cancellationToken);
    }

    public async Task<StockReconciliation?> LockReconciliationForUpdateAsync(
        int reconciliationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockReconciliations
            .FromSqlInterpolated($"""
                SELECT *
                FROM "StockReconciliations"
                WHERE "Id" = {reconciliationId}
                FOR UPDATE
                """)
            .Include(reconciliation => reconciliation.Items)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(
        StockReconciliation reconciliation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reconciliation);

        await _dbContext.StockReconciliations.AddAsync(
            reconciliation,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    public async Task<long> GetNextReferenceSequenceValueAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database
            .SqlQueryRaw<long>(
                """SELECT nextval('"StockReconciliationReferenceSequence"') AS "Value" """)
            .SingleAsync(cancellationToken);
    }
}
