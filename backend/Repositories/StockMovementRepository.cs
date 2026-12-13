using backend.DTOs.StockMovements;
using backend.Data;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories;

public sealed class StockMovementRepository : IStockMovementRepository
{
    private readonly AppDbContext _dbContext;

    public StockMovementRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    // Stock Movement queries
    public async Task<StockMovement?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockMovements
            .AsSplitQuery()
            .Include(movement => movement.SourceWarehouse)
            .Include(movement => movement.DestinationWarehouse)
            .Include(movement => movement.CreatedByUser)
            .Include(movement => movement.PostedByUser)
            .Include(movement => movement.ReversalOfMovement)
            .Include(movement => movement.ReversalMovement)
            .Include(movement => movement.Items)
                .ThenInclude(item => item.Product)
            .Include(movement => movement.Items)
                .ThenInclude(item => item.SourceLocation)
            .Include(movement => movement.Items)
                .ThenInclude(item => item.DestinationLocation)
            .FirstOrDefaultAsync(
                movement => movement.Id == id,
                cancellationToken);
    }

    public async Task<StockMovement?> GetByIdForUserAsync(
    int id,
    int currentUserId,
    bool canViewAllDrafts,
    CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (currentUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentUserId));
        }

        IQueryable<StockMovement> query =
            _dbContext.StockMovements
                .AsNoTracking();

        if (!canViewAllDrafts)
        {
            query = query.Where(movement =>

                    movement.Status != StockMovementStatus.Draft ||
                    movement.CreatedByUserId == currentUserId
                );
        }

        return await query
            .AsSplitQuery()
            .Include(movement => movement.SourceWarehouse)
            .Include(movement => movement.DestinationWarehouse)
            .Include(movement => movement.CreatedByUser)
            .Include(movement => movement.PostedByUser)
            .Include(movement => movement.ReversalOfMovement)
            .Include(movement => movement.ReversalMovement)
            .Include(movement => movement.Items)
                .ThenInclude(item => item.Product)
            .Include(movement => movement.Items)
                .ThenInclude(item => item.SourceLocation)
            .Include(movement => movement.Items)
                .ThenInclude(item => item.DestinationLocation)
            .FirstOrDefaultAsync(
                movement => movement.Id == id,
                cancellationToken);
    }

    public async Task<bool> ExistsByReferenceNumberAsync(
        string referenceNumber,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockMovements
            .AsNoTracking()
            .AnyAsync(
                movement =>
                    movement.ReferenceNumber == referenceNumber,
                cancellationToken);
    }

    public async Task<bool> HasReversalAsync(
        int originalMovementId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockMovements
            .AsNoTracking()
            .AnyAsync(
                movement =>
                    movement.ReversalOfMovementId == originalMovementId,
                cancellationToken);
    }

    // Related entity queries
    public async Task<Product?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                product => product.Id == productId,
                cancellationToken);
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

    public async Task<InventoryBalance?> GetInventoryBalanceAsync(
        int productId,
        int warehouseLocationId,
        CancellationToken cancellationToken = default)
    {
        // Keep this entity tracked because the service will update
        // its QuantityOnHand and QuantityReserved values.
        return await _dbContext.InventoryBalances
            .FirstOrDefaultAsync(
                balance =>
                    balance.ProductId == productId &&
                    balance.WarehouseLocationId == warehouseLocationId,
                cancellationToken);
    }

    public async Task<InventoryBalance?> LockInventoryBalanceForUpdateAsync(
    int productId,
    int warehouseLocationId,
    CancellationToken cancellationToken = default)
    {
        return await _dbContext.InventoryBalances
            .FromSqlInterpolated($"""
            SELECT *
            FROM "InventoryBalances"
            WHERE "ProductId" = {productId}
              AND "WarehouseLocationId" = {warehouseLocationId}
            FOR UPDATE
            """)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Create entities
    public async Task AddAsync(
        StockMovement movement,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.StockMovements.AddAsync(
            movement,
            cancellationToken);
    }

    public async Task AddInventoryBalanceAsync(
        InventoryBalance inventoryBalance,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.InventoryBalances.AddAsync(
            inventoryBalance,
            cancellationToken);
    }

    public void RemoveItems(
    IEnumerable<StockMovementItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _dbContext.StockMovementItems.RemoveRange(items);
    }
    // Persistence
    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // Transactions
    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    // PostgreSQL row locking
    public async Task<bool> LockStockMovementForUpdateAsync(
        int movementId,
        CancellationToken cancellationToken = default)
    {
        var lockedId = await _dbContext.Database
            .SqlQuery<int>(
                $"""
                SELECT "Id" AS "Value"
                FROM "StockMovements"
                WHERE "Id" = {movementId}
                FOR UPDATE
                """)
            .FirstOrDefaultAsync(cancellationToken);

        return lockedId != 0;
    }

    public async Task<IReadOnlyList<int>> LockWarehouseLocationsForUpdateAsync(
        IReadOnlyCollection<int> locationIds,
        CancellationToken cancellationToken = default)
    {
        if (locationIds.Count == 0)
        {
            return Array.Empty<int>();
        }

        var lockedIds = new List<int>();

        // Always lock locations in ascending ID order.
        // This helps reduce deadlock risk when concurrent
        // movements access multiple locations.
        foreach (var locationId in locationIds
                     .Where(id => id > 0)
                     .Distinct()
                     .OrderBy(id => id))
        {
            var lockedId = await _dbContext.Database
                .SqlQuery<int>(
                    $"""
                    SELECT "Id" AS "Value"
                    FROM "WarehouseLocations"
                    WHERE "Id" = {locationId}
                    FOR UPDATE
                    """)
                .FirstOrDefaultAsync(cancellationToken);

            if (lockedId != 0)
            {
                lockedIds.Add(lockedId);
            }
        }

        return lockedIds;
    }

    public async Task<long> GetNextReferenceSequenceValueAsync(
    CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database
            .SqlQueryRaw<long>(
                """SELECT nextval('"StockMovementReferenceSequence"') AS "Value" """)
            .SingleAsync(cancellationToken);
    }


    public async Task<(IReadOnlyList<StockMovement> Items, int TotalCount)>
      GetAllAsync(
          StockMovementQueryDto query,
          int currentUserId,
          bool canViewAllDrafts,
          CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (currentUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentUserId));
        }

        IQueryable<StockMovement> movements =
            _dbContext.StockMovements
                .AsNoTracking();

        // 1. Security filter must be applied first.
        if (!canViewAllDrafts)
        {
            movements = movements.Where(movement =>

                    movement.Status != StockMovementStatus.Draft &&
                    movement.CreatedByUserId == currentUserId
                );
        }

        // 2. Search by Reference Number or Reason.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();

            movements = movements.Where(movement =>
                movement.ReferenceNumber.Contains(search) ||
                (
                    movement.Reason != null &&
                    movement.Reason.Contains(search)
                ));
        }

        // 3. Movement Type.
        if (query.MovementType.HasValue)
        {
            movements = movements.Where(movement =>
                movement.MovementType == query.MovementType.Value);
        }

        // 4. Status.
        if (query.Status.HasValue)
        {
            movements = movements.Where(movement =>
                movement.Status == query.Status.Value);
        }

        // 5. Source Warehouse.
        if (query.SourceWarehouseId.HasValue)
        {
            movements = movements.Where(movement =>
                movement.SourceWarehouseId ==
                query.SourceWarehouseId.Value);
        }

        // 6. Destination Warehouse.
        if (query.DestinationWarehouseId.HasValue)
        {
            movements = movements.Where(movement =>
                movement.DestinationWarehouseId ==
                query.DestinationWarehouseId.Value);
        }

        // 7. Date range.
        if (query.FromDateUtc.HasValue)
        {
            movements = movements.Where(movement =>
                movement.CreatedAtUtc >= query.FromDateUtc.Value);
        }

        if (query.ToDateUtc.HasValue)
        {
            movements = movements.Where(movement =>
                movement.CreatedAtUtc <= query.ToDateUtc.Value);
        }

        // 8. Count after security and all filters.
        var totalCount = await movements.CountAsync(
            cancellationToken);

        // 9. Validate sorting.
        var sortBy = query.SortBy?.Trim().ToLowerInvariant();
        var sortOrder = query.SortOrder?.Trim();

        var sortDescending = string.Equals(
            sortOrder,
            "desc",
            StringComparison.OrdinalIgnoreCase);

        if (!string.Equals(
                sortOrder,
                "asc",
                StringComparison.OrdinalIgnoreCase) &&
            !sortDescending)
        {
            throw new ArgumentException(
                "SortOrder must be either 'asc' or 'desc'.",
                nameof(query.SortOrder));
        }

        IOrderedQueryable<StockMovement> orderedMovements =
            (sortBy, sortDescending) switch
            {
                ("id", false) =>
                    movements.OrderBy(m => m.Id),

                ("id", true) =>
                    movements.OrderByDescending(m => m.Id),

                ("referencenumber", false) =>
                    movements.OrderBy(m => m.ReferenceNumber),

                ("referencenumber", true) =>
                    movements.OrderByDescending(m => m.ReferenceNumber),

                ("movementtype", false) =>
                    movements.OrderBy(m => m.MovementType),

                ("movementtype", true) =>
                    movements.OrderByDescending(m => m.MovementType),

                ("status", false) =>
                    movements.OrderBy(m => m.Status),

                ("status", true) =>
                    movements.OrderByDescending(m => m.Status),

                ("createdatutc", false) =>
                    movements.OrderBy(m => m.CreatedAtUtc),

                ("createdatutc", true) =>
                    movements.OrderByDescending(m => m.CreatedAtUtc),

                _ => throw new ArgumentException(
                    "Unsupported SortBy value.",
                    nameof(query.SortBy))
            };

        // 10. Stable pagination.
        var items = await orderedMovements
            .ThenBy(m => m.Id)
            .Include(m => m.SourceWarehouse)
            .Include(m => m.DestinationWarehouse)
            .Include(m => m.CreatedByUser)
            .Include(m => m.Items)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
