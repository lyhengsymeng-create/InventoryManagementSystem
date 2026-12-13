
using backend.DTOs.StockMovements;
using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IStockMovementRepository
{
    Task<StockMovement?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<StockMovement?> GetByIdForUserAsync(
       int id,
       int currentUserId,
       bool canViewAllDrafts,
       CancellationToken cancellationToken = default);


    Task<bool> ExistsByReferenceNumberAsync(
        string referenceNumber,
        CancellationToken cancellationToken = default);

    Task<bool> HasReversalAsync(
        int originalMovementId,
        CancellationToken cancellationToken = default);

    Task<Product?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task<WarehouseLocation?> GetWarehouseLocationByIdAsync(
        int locationId,
        CancellationToken cancellationToken = default);

    Task<InventoryBalance?> GetInventoryBalanceAsync(
        int productId,
        int warehouseLocationId,
        CancellationToken cancellationToken = default);

    Task<InventoryBalance?> LockInventoryBalanceForUpdateAsync(
    int productId,
    int warehouseLocationId,
    CancellationToken cancellationToken = default);

    Task AddAsync(
        StockMovement movement,
        CancellationToken cancellationToken = default);

    void RemoveItems(
    IEnumerable<StockMovementItem> items);

    Task AddInventoryBalanceAsync(
        InventoryBalance inventoryBalance,
        CancellationToken cancellationToken = default);

    // Security-aware list query.
    // STAFF: only their own Drafts + all Posted/Cancelled movements.
    // MANAGER/ADMIN: all movements.
    Task<(IReadOnlyList<StockMovement> Items, int TotalCount)> GetAllAsync(
        StockMovementQueryDto query,
        int currentUserId,
        bool canViewAllDrafts,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<bool> LockStockMovementForUpdateAsync(
        int movementId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> LockWarehouseLocationsForUpdateAsync(
        IReadOnlyCollection<int> locationIds,
        CancellationToken cancellationToken = default);

    Task<long> GetNextReferenceSequenceValueAsync(
        CancellationToken cancellationToken = default);
}
