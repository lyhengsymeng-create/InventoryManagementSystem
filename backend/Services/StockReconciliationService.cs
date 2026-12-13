
using backend.DTOs.StockReconciliations;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class StockReconciliationService
    : IStockReconciliationService
{
    private readonly IStockReconciliationRepository _repository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IStockReconciliationReferenceNumberGenerator _referenceNumberGenerator;
    private readonly IStockMovementReferenceNumberGenerator _stockMovementReferenceNumberGenerator;
    private readonly IStockMovementPostingService _stockMovementPostingService;

    public StockReconciliationService(
        IStockReconciliationRepository repository,
        IStockMovementRepository stockMovementRepository,
        IStockReconciliationReferenceNumberGenerator referenceNumberGenerator,
        IStockMovementReferenceNumberGenerator stockMovementReferenceNumberGenerator,
        IStockMovementPostingService stockMovementPostingService)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(stockMovementRepository);
        ArgumentNullException.ThrowIfNull(referenceNumberGenerator);
        ArgumentNullException.ThrowIfNull(stockMovementReferenceNumberGenerator);
        ArgumentNullException.ThrowIfNull(stockMovementPostingService);

        _repository = repository;
        _stockMovementRepository = stockMovementRepository;
        _referenceNumberGenerator = referenceNumberGenerator;
        _stockMovementReferenceNumberGenerator = stockMovementReferenceNumberGenerator;
        _stockMovementPostingService = stockMovementPostingService;
    }

    public async Task<StockReconciliationResponseDto> CreateDraftAsync(
        CreateStockReconciliationRequestDto request,
        int createdByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (createdByUserId <= 0)
        {
            throw new ArgumentException(
                "CreatedByUserId must be greater than zero.",
                nameof(createdByUserId));
        }

        if (request.WarehouseLocationId <= 0)
        {
            throw new ArgumentException(
                "WarehouseLocationId must be greater than zero.");
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        // Lock the location before reading the inventory snapshot.
        var location = await _repository.LockWarehouseLocationForUpdateAsync(
            request.WarehouseLocationId,
            cancellationToken);

        if (location is null ||
            !location.IsActive ||
            location.Warehouse is null ||
            !location.Warehouse.IsActive)
        {
            throw new InvalidStockReconciliationStateException(
                "The warehouse location is unavailable.");
        }

        if (!string.Equals(
                location.LocationType,
                WarehouseLocationTypes.SELLABLE,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidStockReconciliationStateException(
                "Stock reconciliation is only allowed for SELLABLE locations.");
        }

        // Read current inventory balances.
        var balances =
            await _repository.GetInventoryBalancesByLocationIdAsync(
                location.Id,
                cancellationToken);

        if (balances.Count == 0)
        {
            throw new InvalidStockReconciliationStateException(
                "There are no inventory balances to reconcile at this location.");
        }

        var referenceNumber =
            await _referenceNumberGenerator.GenerateAsync(
                cancellationToken);

        var now = DateTime.UtcNow;

        var reconciliation = new StockReconciliation
        {
            ReferenceNumber = referenceNumber,
            WarehouseLocationId = location.Id,
            Status = StockReconciliationStatus.Draft,
            Reason = NormalizeOptionalText(request.Reason),
            Notes = NormalizeOptionalText(request.Notes),
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        // Snapshot system quantity for every product at this location.
        foreach (var balance in balances)
        {
            reconciliation.Items.Add(
                new StockReconciliationItem
                {
                    ProductId = balance.ProductId,
                    SystemQuantity = balance.QuantityOnHand,
                    CountedQuantity = null,
                    CreatedAtUtc = now
                });
        }

        await _repository.AddAsync(
            reconciliation,
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var created = await _repository.GetByIdAsync(
            reconciliation.Id,
            cancellationToken);

        if (created is null)
        {
            throw new StockReconciliationNotFoundException(
                reconciliation.Id);
        }

        return MapToResponse(created);
    }

    public async Task<StockReconciliationResponseDto> GetByIdAsync(
        int id,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (currentUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentUserId));
        }

        var reconciliation = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (reconciliation is null)
        {
            throw new StockReconciliationNotFoundException(id);
        }

        EnsureCanAccess(
            reconciliation,
            currentUserId,
            canManageOthers);

        return MapToResponse(reconciliation);
    }

    public async Task<StockReconciliationResponseDto> UpdateCountAsync(
        int id,
        int itemId,
        UpdateStockReconciliationCountRequestDto request,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (itemId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemId));
        }

        if (currentUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentUserId));
        }

        ValidateCountedQuantity(request.CountedQuantity);

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        var reconciliation =
            await _repository.LockReconciliationForUpdateAsync(
                id,
                cancellationToken);

        if (reconciliation is null)
        {
            throw new StockReconciliationNotFoundException(id);
        }

        EnsureCanAccess(
            reconciliation,
            currentUserId,
            canManageOthers);

        EnsureDraft(reconciliation);

        var item = reconciliation.Items.FirstOrDefault(
            x => x.Id == itemId);

        if (item is null)
        {
            throw new StockReconciliationItemNotFoundException(
                itemId,
                id);
        }

        item.CountedQuantity = request.CountedQuantity;
        item.Notes = NormalizeOptionalText(request.Notes);

        reconciliation.UpdatedAtUtc = DateTime.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var updated = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (updated is null)
        {
            throw new StockReconciliationNotFoundException(id);
        }

        return MapToResponse(updated);
    }

    public async Task<StockReconciliationResponseDto> PostAsync(
        int id,
        int postedByUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (postedByUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(postedByUserId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        // Lock reconciliation first.
        var reconciliation =
            await _repository.LockReconciliationForUpdateAsync(
                id,
                cancellationToken);

        if (reconciliation is null)
        {
            throw new StockReconciliationNotFoundException(id);
        }

        EnsureCanAccess(
            reconciliation,
            postedByUserId,
            canManageOthers);

        EnsureDraft(reconciliation);

        if (reconciliation.Items.Count == 0)
        {
            throw new InvalidStockReconciliationStateException(
                "Cannot post a reconciliation without items.");
        }

        if (reconciliation.Items.Any(
                item => !item.CountedQuantity.HasValue))
        {
            throw new InvalidStockReconciliationStateException(
                "All reconciliation items must be counted before posting.");
        }

        // Lock warehouse location.
        var location =
            await _repository.LockWarehouseLocationForUpdateAsync(
                reconciliation.WarehouseLocationId,
                cancellationToken);

        if (location is null ||
            !location.IsActive ||
            location.Warehouse is null ||
            !location.Warehouse.IsActive ||
            !string.Equals(
                location.LocationType,
                WarehouseLocationTypes.SELLABLE,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidStockReconciliationStateException(
                "The warehouse location is unavailable for reconciliation.");
        }

        // Re-read current balances after acquiring the location lock.
        var currentBalances =
            await _repository.GetInventoryBalancesByLocationIdAsync(
                location.Id,
                cancellationToken);

        // Detect products added or removed since the snapshot.
        var snapshotProductIds = reconciliation.Items
            .Select(item => item.ProductId)
            .OrderBy(id => id)
            .ToArray();

        var currentProductIds = currentBalances
            .Select(balance => balance.ProductId)
            .OrderBy(id => id)
            .ToArray();

        if (!snapshotProductIds.SequenceEqual(currentProductIds))
        {
            throw new InvalidStockReconciliationStateException(
                "Inventory products have changed since this reconciliation was created. " +
                "Create a new reconciliation and count again.");
        }

        var currentBalanceByProduct = currentBalances
            .ToDictionary(balance => balance.ProductId);

        // Verify system quantity has not changed since snapshot.
        foreach (var item in reconciliation.Items)
        {
            var currentBalance =
                currentBalanceByProduct[item.ProductId];

            if (currentBalance.QuantityOnHand != item.SystemQuantity)
            {
                throw new InvalidStockReconciliationStateException(
                    $"System quantity for product {item.ProductId} has changed " +
                    "since this reconciliation was created. Create a new reconciliation.");
            }
        }

        // Calculate variances.
        var positiveVarianceItems = new List<StockMovementItem>();
        var negativeVarianceItems = new List<StockMovementItem>();

        foreach (var item in reconciliation.Items)
        {
            var variance =
                item.CountedQuantity!.Value - item.SystemQuantity;

            if (variance > 0)
            {
                positiveVarianceItems.Add(
                    new StockMovementItem
                    {
                        ProductId = item.ProductId,
                        DestinationLocationId = location.Id,
                        Quantity = variance
                    });
            }
            else if (variance < 0)
            {
                negativeVarianceItems.Add(
                    new StockMovementItem
                    {
                        ProductId = item.ProductId,
                        SourceLocationId = location.Id,
                        Quantity = Math.Abs(variance)
                    });
            }
        }

        var now = DateTime.UtcNow;

        // Positive variance -> Adjustment In.
        if (positiveVarianceItems.Count > 0)
        {
            await CreateAndPostAdjustmentAsync(
                movementType: StockMovementType.AdjustmentIn,
                warehouseId: location.WarehouseId,
                items: positiveVarianceItems,
                reconciliation: reconciliation,
                postedByUserId: postedByUserId,
                now: now,
                cancellationToken: cancellationToken);
        }

        // Negative variance -> Adjustment Out.
        if (negativeVarianceItems.Count > 0)
        {
            await CreateAndPostAdjustmentAsync(
                movementType: StockMovementType.AdjustmentOut,
                warehouseId: location.WarehouseId,
                items: negativeVarianceItems,
                reconciliation: reconciliation,
                postedByUserId: postedByUserId,
                now: now,
                cancellationToken: cancellationToken);
        }

        reconciliation.Status = StockReconciliationStatus.Posted;
        reconciliation.PostedByUserId = postedByUserId;
        reconciliation.PostedAtUtc = now;
        reconciliation.UpdatedAtUtc = now;

        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var posted = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (posted is null)
        {
            throw new StockReconciliationNotFoundException(id);
        }

        return MapToResponse(posted);
    }


    public async Task CancelAsync(
        int id,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        if (currentUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentUserId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        var reconciliation =
            await _repository.LockReconciliationForUpdateAsync(
                id,
                cancellationToken);

        if (reconciliation is null)
        {
            throw new StockReconciliationNotFoundException(id);
        }

        EnsureCanAccess(
            reconciliation,
            currentUserId,
            canManageOthers);

        EnsureDraft(reconciliation);

        reconciliation.Status = StockReconciliationStatus.Cancelled;
        reconciliation.UpdatedAtUtc = DateTime.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task CreateAndPostAdjustmentAsync(
        StockMovementType movementType,
        int warehouseId,
        List<StockMovementItem> items,
        StockReconciliation reconciliation,
        int postedByUserId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return;
        }

        var referenceNumber =
            await _stockMovementReferenceNumberGenerator.GenerateAsync(
                cancellationToken);

        var movement = new StockMovement
        {
            ReferenceNumber = referenceNumber,
            MovementType = movementType,
            Status = StockMovementStatus.Posted,

            SourceWarehouseId =
                movementType == StockMovementType.AdjustmentOut
                    ? warehouseId
                    : null,

            DestinationWarehouseId =
                movementType == StockMovementType.AdjustmentIn
                    ? warehouseId
                    : null,

            Reason =
                $"Stock reconciliation {reconciliation.ReferenceNumber}",

            Notes =
                $"Automatically generated from stock reconciliation " +
                $"{reconciliation.ReferenceNumber}.",

            CreatedByUserId = postedByUserId,
            PostedByUserId = postedByUserId,
            CreatedAtUtc = now,
            PostedAtUtc = now
        };

        foreach (var item in items)
        {
            movement.Items.Add(item);
        }

        // Add movement to the same DbContext / transaction.
        await _stockMovementRepository.AddAsync(
            movement,
            cancellationToken);

        // Shared posting service applies actual inventory changes.
        // It does not create or commit its own transaction.
        await _stockMovementPostingService.ApplyStockChangesAsync(
            movement.Items,
            movement.SourceWarehouseId,
            movement.DestinationWarehouseId,
            movement.MovementType,
            cancellationToken);
    }

    // =========================================================
    // 7. RESPONSE MAPPING
    // =========================================================

    private static StockReconciliationResponseDto MapToResponse(
        StockReconciliation reconciliation)
    {
        var items = reconciliation.Items
            .OrderBy(item => item.Id)
            .Select(item => new StockReconciliationItemResponseDto
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                ProductSku = item.Product.SKU,
                SystemQuantity = item.SystemQuantity,
                CountedQuantity = item.CountedQuantity,
                Variance = item.Variance,
                Notes = item.Notes
            })
            .ToList();

        var variances = items
            .Where(item => item.Variance.HasValue)
            .Select(item => item.Variance!.Value)
            .ToList();

        return new StockReconciliationResponseDto
        {
            Id = reconciliation.Id,
            ReferenceNumber = reconciliation.ReferenceNumber,
            Status = reconciliation.Status,

            WarehouseLocationId =
                reconciliation.WarehouseLocationId,

            WarehouseLocationCode =
                reconciliation.WarehouseLocation.Code,

            WarehouseLocationName =
                reconciliation.WarehouseLocation.Name,

            LocationType =
                reconciliation.WarehouseLocation.LocationType,

            WarehouseId =
                reconciliation.WarehouseLocation.WarehouseId,

            WarehouseName =
                reconciliation.WarehouseLocation.Warehouse.Name,

            Reason = reconciliation.Reason,
            Notes = reconciliation.Notes,

            CreatedByUserId = reconciliation.CreatedByUserId,
            CreatedByUserName =
                reconciliation.CreatedByUser.FullName,

            PostedByUserId = reconciliation.PostedByUserId,
            PostedByUserName =
                reconciliation.PostedByUser?.FullName,

            CreatedAtUtc = reconciliation.CreatedAtUtc,
            UpdatedAtUtc = reconciliation.UpdatedAtUtc,
            PostedAtUtc = reconciliation.PostedAtUtc,

            ItemCount = items.Count,

            CountedItemCount = items.Count(
                item => item.CountedQuantity.HasValue),

            TotalPositiveVariance = variances
                .Where(variance => variance > 0)
                .Sum(),

            TotalNegativeVariance = variances
                .Where(variance => variance < 0)
                .Sum(),

            Items = items
        };
    }


    private static void EnsureCanAccess(
        StockReconciliation reconciliation,
        int currentUserId,
        bool canManageOthers)
    {
        // STAFF can access their own Drafts.
        // MANAGER / ADMIN can access other users' Drafts.
        // Posted and Cancelled records are visible to all authorized users.
        if (reconciliation.Status == StockReconciliationStatus.Draft &&
            reconciliation.CreatedByUserId != currentUserId &&
            !canManageOthers)
        {
            // Return Not Found to avoid exposing another user's Draft.
            throw new StockReconciliationNotFoundException(
                reconciliation.Id);
        }
    }

    private static void EnsureDraft(
        StockReconciliation reconciliation)
    {
        if (reconciliation.Status != StockReconciliationStatus.Draft)
        {
            throw new InvalidStockReconciliationStateException(
                $"Stock reconciliation {reconciliation.ReferenceNumber} " +
                "is not in Draft status.");
        }
    }

    private static void ValidateCountedQuantity(decimal quantity)
    {
        if (quantity < 0)
        {
            throw new ArgumentException(
                "CountedQuantity cannot be negative.");
        }

        if (quantity > 999999999999999.999m)
        {
            throw new ArgumentException(
                "CountedQuantity exceeds the maximum allowed value.");
        }

        if (decimal.Round(quantity, 3) != quantity)
        {
            throw new ArgumentException(
                "CountedQuantity supports a maximum of 3 decimal places.");
        }
    }

    private static string? NormalizeOptionalText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}
