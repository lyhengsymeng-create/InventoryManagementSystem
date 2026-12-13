
using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IStockReconciliationRepository
{
    Task<WarehouseLocation?> GetWarehouseLocationByIdAsync(
        int locationId,
        CancellationToken cancellationToken = default);

    Task<WarehouseLocation?> LockWarehouseLocationForUpdateAsync(
        int locationId,
        CancellationToken cancellationToken = default);

    Task<List<InventoryBalance>> GetInventoryBalancesByLocationIdAsync(
        int locationId,
        CancellationToken cancellationToken = default);

    Task<StockReconciliation?> GetByIdAsync(
        int reconciliationId,
        CancellationToken cancellationToken = default);

    Task<StockReconciliation?> LockReconciliationForUpdateAsync(
        int reconciliationId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        StockReconciliation reconciliation,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<long> GetNextReferenceSequenceValueAsync(
        CancellationToken cancellationToken = default);
}
