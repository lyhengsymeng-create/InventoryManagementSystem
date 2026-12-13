
using backend.DTOs.StockMovements;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public class StockMovementService : IStockMovementService
{
    private readonly IStockMovementRepository _repository;
    private readonly IStockMovementReferenceNumberGenerator _referenceNumberGenerator;
    private readonly IStockMovementPostingService _stockMovementPostingService;

    public StockMovementService(
        IStockMovementRepository repository,
        IStockMovementReferenceNumberGenerator referenceNumberGenerator,
        IStockMovementPostingService  stockMovementPostingService)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(referenceNumberGenerator);
        ArgumentNullException.ThrowIfNull(stockMovementPostingService);


        _repository = repository;
        _referenceNumberGenerator = referenceNumberGenerator;
        _stockMovementPostingService = stockMovementPostingService;
    }


    public async Task<StockMovementResponseDto> GetByIdAsync(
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

        var movement = await _repository.GetByIdForUserAsync(
            id,
            currentUserId,
            canViewAllDrafts,
            cancellationToken);

        if (movement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        return MapToResponse(movement);
    }
    public async Task<StockMovementListResponseDto> GetAllAsync(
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

        if (query.Page < 1)
        {
            throw new ArgumentException(
                "Page must be greater than zero.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new ArgumentException(
                "PageSize must be between 1 and 100.");
        }

        if (query.FromDateUtc.HasValue &&
            query.ToDateUtc.HasValue &&
            query.FromDateUtc.Value > query.ToDateUtc.Value)
        {
            throw new ArgumentException(
                "FromDateUtc cannot be later than ToDateUtc.");
        }

        var result = await _repository.GetAllAsync(
            query,
            currentUserId,
            canViewAllDrafts,
            cancellationToken);

        var items = result.Items
            .Select(MapToListItem)
            .ToList();

        var totalPages = (int)Math.Ceiling(
            result.TotalCount / (double)query.PageSize);

        return new StockMovementListResponseDto
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = totalPages
        };
    }


    public async Task<StockMovementResponseDto> CreateDraftAsync(
        StockMovementDraftRequestDto request,
        int createdByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (createdByUserId <= 0)
            throw new ArgumentException(
                "CreatedByUserId must be greater than zero.",
                nameof(createdByUserId));

        await ValidateDraftAsync(request, cancellationToken);

        var referenceNumber =
            await _referenceNumberGenerator.GenerateAsync(
                cancellationToken);

        var movement = new StockMovement
        {
            ReferenceNumber = referenceNumber,
            MovementType = request.MovementType,
            Status = StockMovementStatus.Draft,

            SourceWarehouseId = request.SourceWarehouseId,
            DestinationWarehouseId = request.DestinationWarehouseId,

            Reason = request.Reason?.Trim(),
            Notes = request.Notes?.Trim(),

            CreatedByUserId = createdByUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var itemRequest in request.Items)
        {
            movement.Items.Add(new StockMovementItem
            {
                ProductId = itemRequest.ProductId,
                SourceLocationId = itemRequest.SourceLocationId,
                DestinationLocationId = itemRequest.DestinationLocationId,
                Quantity = itemRequest.Quantity
            });
        }

        await _repository.AddAsync(
            movement,
            cancellationToken);

        await _repository.SaveChangesAsync(
            cancellationToken);

        var savedMovement = await _repository.GetByIdAsync(
            movement.Id,
            cancellationToken);

        if (savedMovement is null)
            throw new StockMovementNotFoundException(movement.Id);

        return MapToResponse(savedMovement);
    }

    public async Task<StockMovementResponseDto> UpdateDraftAsync(
       int id,
       StockMovementDraftRequestDto request,
       int currentUserId,
       bool canManageOthers,
       CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        ArgumentNullException.ThrowIfNull(request);

        if (currentUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentUserId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // 1. Lock the movement before reading/modifying it.
        var locked =
            await _repository.LockStockMovementForUpdateAsync(
                id,
                cancellationToken);

        if (!locked)
        {
            throw new StockMovementNotFoundException(id);
        }

        // 2. Load the movement with its items.
        var movement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (movement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        // 3. Verify ownership before checking the state.
        EnsureDraftAccess(
            movement,
            currentUserId,
            canManageOthers);

        // 4. Only Draft movements may be updated.
        EnsureDraft(movement);

        // 5. Validate the new request.
        await ValidateDraftAsync(
            request,
            cancellationToken);

        // 6. Update movement header.
        movement.MovementType = request.MovementType;
        movement.SourceWarehouseId = request.SourceWarehouseId;
        movement.DestinationWarehouseId = request.DestinationWarehouseId;
        movement.Reason = request.Reason?.Trim();
        movement.Notes = request.Notes?.Trim();

        // 7. Replace existing Draft items
        // Explicitly mark old items as Deleted before removing
        // them from the required StockMovement relationship.
        var existingItems = movement.Items.ToList();

        _repository.RemoveItems(existingItems);

        foreach (var existingItem in existingItems)
        {
            movement.Items.Remove(existingItem);
        }

        // Add replacement items.
        foreach (var itemRequest in request.Items)
        {
            movement.Items.Add(new StockMovementItem
            {
                ProductId = itemRequest.ProductId,
                SourceLocationId = itemRequest.SourceLocationId,
                DestinationLocationId = itemRequest.DestinationLocationId,
                Quantity = itemRequest.Quantity
            });
        }


        // 8. Save and commit atomically.
        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        // 9. Reload the saved movement for response mapping.
        var updatedMovement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (updatedMovement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        return MapToResponse(updatedMovement);
    }

    public async Task<StockMovementResponseDto> PostAsync(
        int id,
        int postedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        if (postedByUserId <= 0)
            throw new ArgumentException(
                "PostedByUserId must be greater than zero.",
                nameof(postedByUserId));

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // Lock the movement first.
        var locked = await _repository.LockStockMovementForUpdateAsync(
            id,
            cancellationToken);

        if (!locked)
            throw new StockMovementNotFoundException(id);

        var movement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (movement is null)
            throw new StockMovementNotFoundException(id);

        EnsureDraft(movement);

        if (movement.MovementType == StockMovementType.Transfer)
        {
            throw new InvalidStockMovementStateException(
                "Transfer movements must use the Dispatch and Receive workflow.");
        }

        // Apply stock changes while holding location locks.
        await _stockMovementPostingService.ApplyStockChangesAsync(
            movement.Items,
            movement.SourceWarehouseId,
            movement.DestinationWarehouseId,
            movement.MovementType,
            cancellationToken);

        movement.Status = StockMovementStatus.Posted;
        movement.PostedByUserId = postedByUserId;
        movement.PostedAtUtc = DateTime.UtcNow;

        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        var postedMovement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (postedMovement is null)
            throw new StockMovementNotFoundException(id);

        return MapToResponse(postedMovement);
    }

    public async Task<StockMovementResponseDto> DispatchAsync(
    int id,
    DispatchStockMovementRequestDto request,
    CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        ArgumentNullException.ThrowIfNull(request);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException(
                "At least one dispatch item is required.",
                nameof(request));
        }

        // 1. Validate request items.
        foreach (var item in request.Items)
        {
            if (item.StockMovementItemId <= 0)
            {
                throw new ArgumentException(
                    "StockMovementItemId must be greater than zero.");
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    "Dispatch quantity must be greater than zero.");
            }
        }

        // Prevent duplicate item IDs in one request.
        var duplicateItemIds = request.Items
            .GroupBy(x => x.StockMovementItemId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateItemIds.Count > 0)
        {
            throw new ArgumentException(
                "A stock movement item cannot appear more than once in a dispatch request.");
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        // 2. Lock the movement.
        var locked = await _repository.LockStockMovementForUpdateAsync(
            id,
            cancellationToken);

        if (!locked)
        {
            throw new StockMovementNotFoundException(id);
        }

        // 3. Load the movement and its items.
        var movement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (movement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        // 4. Only Transfer movements use Dispatch.
        if (movement.MovementType != StockMovementType.Transfer)
        {
            throw new InvalidStockMovementStateException(
                "Only Transfer movements can be dispatched.");
        }

        // 5. Validate movement status.
        var allowedStatuses = new[]
        {
        StockMovementStatus.Draft,
        StockMovementStatus.PartiallyDispatched,
        StockMovementStatus.InTransit,
        StockMovementStatus.PartiallyReceived
    };

        if (!allowedStatuses.Contains(movement.Status))
        {
            throw new InvalidStockMovementStateException(
                $"A transfer with status {movement.Status} cannot be dispatched.");
        }

        // 6. Match request items with movement items.
        var requestedItems = new List<(
            StockMovementItem Item,
            DispatchStockMovementItemRequestDto Request)>();

        foreach (var requestedItem in request.Items)
        {
            var movementItem = movement.Items.FirstOrDefault(
                x => x.Id == requestedItem.StockMovementItemId);

            if (movementItem is null)
            {
                throw new ArgumentException(
                    $"Stock movement item {requestedItem.StockMovementItemId} does not belong to movement {id}.");
            }

            // Cumulative dispatch cannot exceed planned quantity.
            if (movementItem.DispatchedQuantity + requestedItem.Quantity
                > movementItem.Quantity)
            {
                throw new InvalidStockMovementStateException(
                    $"Dispatch quantity exceeds the remaining planned quantity for movement item {movementItem.Id}.");
            }

            requestedItems.Add((movementItem, requestedItem));
        }

        // 7. Prepare source stock deductions.
        var stockOutItems = requestedItems
            .Select(x => new StockMovementItem
            {
                ProductId = x.Item.ProductId,
                SourceLocationId = x.Item.SourceLocationId,
                DestinationLocationId = null,
                Quantity = x.Request.Quantity
            })
            .ToList();

        // 8. Deduct actual dispatched quantities from source inventory.
        await _stockMovementPostingService.ApplyStockChangesAsync(
            stockOutItems,
            movement.SourceWarehouseId,
            null,
            StockMovementType.Transfer,
            cancellationToken);

        // 9. Update cumulative dispatched quantities.
        foreach (var requestedItem in requestedItems)
        {
            requestedItem.Item.DispatchedQuantity +=
                requestedItem.Request.Quantity;
        }

        // 10. Determine the new movement status.
        bool allItemsFullyDispatched = movement.Items.All(
            x => x.DispatchedQuantity == x.Quantity);

        bool anyItemDispatched = movement.Items.Any(
            x => x.DispatchedQuantity > 0);

        bool anyItemReceived = movement.Items.Any(
            x => x.ReceivedQuantity > 0);

        if (!anyItemDispatched)
        {
            movement.Status = StockMovementStatus.Draft;
        }
        else if (anyItemReceived)
        {
            movement.Status = StockMovementStatus.PartiallyReceived;
        }
        else if (allItemsFullyDispatched)
        {
            movement.Status = StockMovementStatus.InTransit;
        }
        else
        {
            movement.Status = StockMovementStatus.PartiallyDispatched;
        }

        // 11. Save and commit atomically.
        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        // 12. Reload and return updated movement.
        var updatedMovement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (updatedMovement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        return MapToResponse(updatedMovement);
    }

    public async Task<StockMovementResponseDto> ReceiveAsync(
    int id,
    ReceiveStockMovementRequestDto request,
    int currentUserId,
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

        ArgumentNullException.ThrowIfNull(request);

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException(
                "At least one receive item is required.",
                nameof(request));
        }

        foreach (var item in request.Items)
        {
            if (item.StockMovementItemId <= 0)
            {
                throw new ArgumentException(
                    "StockMovementItemId must be greater than zero.");
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    "Receive quantity must be greater than zero.");
            }
        }

        var duplicateItemIds = request.Items
            .GroupBy(x => x.StockMovementItemId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateItemIds.Count > 0)
        {
            throw new ArgumentException(
                "A stock movement item cannot appear more than once in a receive request.");
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        var locked = await _repository.LockStockMovementForUpdateAsync(
            id,
            cancellationToken);

        if (!locked)
        {
            throw new StockMovementNotFoundException(id);
        }

        var movement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (movement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        if (movement.MovementType != StockMovementType.Transfer)
        {
            throw new InvalidStockMovementStateException(
                "Only Transfer movements can be received.");
        }

        var allowedStatuses = new[]
        {
        StockMovementStatus.PartiallyDispatched,
        StockMovementStatus.InTransit,
        StockMovementStatus.PartiallyReceived
    };

        if (!allowedStatuses.Contains(movement.Status))
        {
            throw new InvalidStockMovementStateException(
                $"A transfer with status {movement.Status} cannot be received.");
        }

        if (!movement.DestinationWarehouseId.HasValue)
        {
            throw new InvalidStockMovementStateException(
                "Destination warehouse is required for receiving a transfer.");
        }

        var requestedItems = new List<(
            StockMovementItem Item,
            ReceiveStockMovementItemRequestDto Request)>();

        foreach (var requestedItem in request.Items)
        {
            var movementItem = movement.Items.FirstOrDefault(
                x => x.Id == requestedItem.StockMovementItemId);

            if (movementItem is null)
            {
                throw new ArgumentException(
                    $"Stock movement item {requestedItem.StockMovementItemId} does not belong to movement {id}.");
            }

            var outstandingQuantity =
                movementItem.DispatchedQuantity -
                movementItem.ReceivedQuantity;

            if (requestedItem.Quantity > outstandingQuantity)
            {
                throw new InvalidStockMovementStateException(
                    $"Receive quantity exceeds the outstanding dispatched quantity for movement item {movementItem.Id}.");
            }

            requestedItems.Add((movementItem, requestedItem));
        }

        var stockInItems = requestedItems
            .Select(x => new StockMovementItem
            {
                ProductId = x.Item.ProductId,
                SourceLocationId = null,
                DestinationLocationId = x.Item.DestinationLocationId,
                Quantity = x.Request.Quantity
            })
            .ToList();

        await _stockMovementPostingService.ApplyStockChangesAsync(
            stockInItems,
            null,
            movement.DestinationWarehouseId,
            StockMovementType.Transfer,
            cancellationToken);

        foreach (var requestedItem in requestedItems)
        {
            requestedItem.Item.ReceivedQuantity +=
                requestedItem.Request.Quantity;
        }

        bool allItemsFullyDispatchedAndReceived = movement.Items.All(
            x =>
                x.DispatchedQuantity == x.Quantity &&
                x.ReceivedQuantity == x.Quantity);

        bool anyItemReceived = movement.Items.Any(
            x => x.ReceivedQuantity > 0);

        bool allItemsFullyDispatched = movement.Items.All(
            x => x.DispatchedQuantity == x.Quantity);

        if (allItemsFullyDispatchedAndReceived)
        {
            movement.Status = StockMovementStatus.Posted;
            movement.PostedByUserId = currentUserId;
            movement.PostedAtUtc = DateTime.UtcNow;
        }
        else if (anyItemReceived)
        {
            movement.Status = StockMovementStatus.PartiallyReceived;
        }
        else if (allItemsFullyDispatched)
        {
            movement.Status = StockMovementStatus.InTransit;
        }
        else
        {
            movement.Status = StockMovementStatus.PartiallyDispatched;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var updatedMovement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (updatedMovement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        return MapToResponse(updatedMovement);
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
            throw new ArgumentOutOfRangeException(
                nameof(currentUserId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // 1. Lock the movement.
        var locked =
            await _repository.LockStockMovementForUpdateAsync(
                id,
                cancellationToken);

        if (!locked)
        {
            throw new StockMovementNotFoundException(id);
        }

        // 2. Load the movement.
        var movement = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (movement is null)
        {
            throw new StockMovementNotFoundException(id);
        }

        // 3. Verify ownership.
        EnsureDraftAccess(
            movement,
            currentUserId,
            canManageOthers);

        // 4. Only Draft can be cancelled.
        EnsureDraft(movement);

        // 5. Change state.
        movement.Status = StockMovementStatus.Cancelled;

        // 6. Persist and commit.
        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);
    }

    public async Task<StockMovementResponseDto> ReverseAsync(
        int id,
        ReverseStockMovementRequestDto request,
        int reversedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        ArgumentNullException.ThrowIfNull(request);

        if (reversedByUserId <= 0)
            throw new ArgumentException(
                "ReversedByUserId must be greater than zero.",
                nameof(reversedByUserId));

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // Lock original movement to prevent concurrent reversals.
        var locked = await _repository.LockStockMovementForUpdateAsync(
            id,
            cancellationToken);

        if (!locked)
            throw new StockMovementNotFoundException(id);

        var original = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (original is null)
            throw new StockMovementNotFoundException(id);

        if (original.Status != StockMovementStatus.Posted)
        {
            throw new InvalidStockMovementStateException(
                "Only Posted stock movements can be reversed.");
        }

        if (original.MovementType == StockMovementType.Reversal ||
            original.ReversalOfMovementId.HasValue)
        {
            throw new InvalidStockMovementStateException(
                "A reversal movement cannot be reversed.");
        }

        var alreadyReversed = await _repository.HasReversalAsync(
            original.Id,
            cancellationToken);

        if (alreadyReversed)
            throw new StockMovementAlreadyReversedException(original.Id);

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException(
                "A reason is required to reverse a movement.");

        // Reverse every item's direction.
        var reversalItems = original.Items
            .Select(item => new StockMovementItem
            {
                ProductId = item.ProductId,
                SourceLocationId = item.DestinationLocationId,
                DestinationLocationId = item.SourceLocationId,
                Quantity = item.Quantity
            })
            .ToList();

        // Apply reverse stock effect immediately.
        await _stockMovementPostingService.ApplyStockChangesAsync(
            reversalItems,
             original.DestinationWarehouseId,
             original.SourceWarehouseId,
             original.MovementType,
            cancellationToken);

        var now = DateTime.UtcNow;

        var reversal = new StockMovement
        {
            ReferenceNumber =
                await _referenceNumberGenerator.GenerateAsync(
                    cancellationToken),

            MovementType = StockMovementType.Reversal,
            Status = StockMovementStatus.Posted,

            // Reverse the warehouse direction.
            SourceWarehouseId = original.DestinationWarehouseId,
            DestinationWarehouseId = original.SourceWarehouseId,

            ReversalOfMovementId = original.Id,

            Reason = request.Reason.Trim(),
            Notes = request.Notes?.Trim(),

            CreatedByUserId = reversedByUserId,
            PostedByUserId = reversedByUserId,

            CreatedAtUtc = now,
            PostedAtUtc = now
        };

        foreach (var item in reversalItems)
        {
            reversal.Items.Add(item);
        }

        await _repository.AddAsync(
            reversal,
            cancellationToken);

        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        var savedReversal = await _repository.GetByIdAsync(
            reversal.Id,
            cancellationToken);

        if (savedReversal is null)
            throw new StockMovementNotFoundException(reversal.Id);

        return MapToResponse(savedReversal);
    }
    private static void EnsureDraftAccess(
        StockMovement movement,
        int currentUserId,
        bool canManageOthers)
    {
        if (movement.CreatedByUserId != currentUserId &&
            !canManageOthers)
        {
            // Return 404 instead of exposing another user's Draft.
            throw new StockMovementNotFoundException(
                movement.Id);
        }
    }

    private static void EnsureDraft(StockMovement movement)
    {
        if (movement.Status != StockMovementStatus.Draft)
        {
            throw new InvalidStockMovementStateException(
                "Only Draft stock movements can be modified or cancelled.");
        }
    }


    private async Task ValidateConditionLocationAsync(
        int locationId,
        int expectedWarehouseId,
        CancellationToken cancellationToken)
    {
        var location =
            await _repository.GetWarehouseLocationByIdAsync(
                locationId,
                cancellationToken);

        if (location is null)
        {
            throw new ArgumentException(
                $"Warehouse location with ID {locationId} was not found.");
        }

        if (!location.IsActive)
        {
            throw new ArgumentException(
                $"Warehouse location {location.Code} is inactive.");
        }

        if (location.WarehouseId != expectedWarehouseId)
        {
            throw new ArgumentException(
                $"Location {location.Code} does not belong to the selected warehouse.");
        }

        if (location.Warehouse is null ||
            !location.Warehouse.IsActive)
        {
            throw new ArgumentException(
                "The selected warehouse does not exist or is inactive.");
        }

        var allowedTypes = new[]
        {
        "SELLABLE",
        "DAMAGED",
        "QUARANTINE"
    };

        if (!allowedTypes.Contains(
                location.LocationType,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Location {location.Code} has an unsupported stock condition.");
        }
    }


    private async Task ValidateDraftAsync(
        StockMovementDraftRequestDto request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // 1. Validate movement type.
        if (!Enum.IsDefined(
                typeof(StockMovementType),
                request.MovementType) ||
            request.MovementType == StockMovementType.Undefined)
        {
            throw new ArgumentException(
                "A valid stock movement type is required.");
        }

        // Reversal movements must be created through ReverseAsync().
        if (request.MovementType == StockMovementType.Reversal)
        {
            throw new InvalidStockMovementStateException(
                "Reversal movements cannot be created as Draft.");
        }

        // 2. Validate items.
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException(
                "A stock movement must contain at least one item.");
        }

        // 3. Determine required warehouse directions.
        var isConditionTransfer =
            request.MovementType ==
            StockMovementType.StockConditionTransfer;

        var requiresSource = request.MovementType is
            StockMovementType.StockOut or
            StockMovementType.AdjustmentOut or
            StockMovementType.Transfer or
            StockMovementType.StockConditionTransfer;

        var requiresDestination = request.MovementType is
            StockMovementType.OpeningStock or
            StockMovementType.StockIn or
            StockMovementType.AdjustmentIn or
            StockMovementType.Transfer or
            StockMovementType.StockConditionTransfer;

        // 4. Validate warehouse requirements.
        if (requiresSource != request.SourceWarehouseId.HasValue)
        {
            throw new ArgumentException(
                "Source warehouse is required or not allowed for this movement type.");
        }

        if (requiresDestination !=
            request.DestinationWarehouseId.HasValue)
        {
            throw new ArgumentException(
                "Destination warehouse is required or not allowed for this movement type.");
        }

        if (request.SourceWarehouseId is <= 0)
        {
            throw new ArgumentException(
                "Source warehouse ID must be greater than zero.");
        }

        if (request.DestinationWarehouseId is <= 0)
        {
            throw new ArgumentException(
                "Destination warehouse ID must be greater than zero.");
        }

        // Condition transfers must stay within the same warehouse.
        if (isConditionTransfer)
        {
            if (request.SourceWarehouseId !=
                request.DestinationWarehouseId)
            {
                throw new ArgumentException(
                    "Stock condition transfers must use the same warehouse.");
            }
        }
        else if (request.SourceWarehouseId.HasValue &&
                 request.SourceWarehouseId ==
                 request.DestinationWarehouseId)
        {
            throw new ArgumentException(
                "Source and destination warehouses must be different.");
        }

        // 5. Validate every movement item.
        foreach (var item in request.Items)
        {
            if (item is null)
            {
                throw new ArgumentException(
                    "Movement items cannot contain null values.");
            }

            if (item.ProductId <= 0)
            {
                throw new ArgumentException(
                    "Product ID must be greater than zero.");
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    "Movement item quantity must be greater than zero.");
            }

            if (requiresSource != item.SourceLocationId.HasValue)
            {
                throw new ArgumentException(
                    "Source location is required or not allowed for this movement type.");
            }

            if (requiresDestination !=
                item.DestinationLocationId.HasValue)
            {
                throw new ArgumentException(
                    "Destination location is required or not allowed for this movement type.");
            }

            if (item.SourceLocationId is <= 0)
            {
                throw new ArgumentException(
                    "Source location ID must be greater than zero.");
            }

            if (item.DestinationLocationId is <= 0)
            {
                throw new ArgumentException(
                    "Destination location ID must be greater than zero.");
            }

            if (item.SourceLocationId.HasValue &&
                item.SourceLocationId == item.DestinationLocationId)
            {
                throw new ArgumentException(
                    "Source and destination locations must be different.");
            }

            // 6. Validate product existence.
            var product = await _repository.GetProductByIdAsync(
                item.ProductId,
                cancellationToken);

            if (product is null)
            {
                throw new ArgumentException(
                    $"Product with ID {item.ProductId} was not found.");
            }

            // 7. Validate source location.
            if (item.SourceLocationId.HasValue)
            {
                if (isConditionTransfer)
                {
                    await ValidateConditionLocationAsync(
                        item.SourceLocationId.Value,
                        request.SourceWarehouseId!.Value,
                        cancellationToken);
                }
                else
                {
                    await ValidateLocationAsync(
                        item.SourceLocationId.Value,
                        request.SourceWarehouseId!.Value,
                        cancellationToken);
                }
            }

            // 8. Validate destination location.
            if (item.DestinationLocationId.HasValue)
            {
                if (isConditionTransfer)
                {
                    await ValidateConditionLocationAsync(
                        item.DestinationLocationId.Value,
                        request.DestinationWarehouseId!.Value,
                        cancellationToken);
                }
                else
                {
                    await ValidateLocationAsync(
                        item.DestinationLocationId.Value,
                        request.DestinationWarehouseId!.Value,
                        cancellationToken);
                }
            }
        }
    }




    private async Task ValidateLocationAsync(
        int locationId,
        int expectedWarehouseId,
        CancellationToken cancellationToken)
    {
        var location = await _repository.GetWarehouseLocationByIdAsync(
            locationId,
            cancellationToken);

        if (location is null)
        {
            throw new ArgumentException(
                $"Warehouse location with ID {locationId} was not found.");
        }

        if (!location.IsActive)
        {
            throw new ArgumentException(
                $"Warehouse location {location.Code} is inactive.");
        }

        if (location.WarehouseId != expectedWarehouseId)
        {
            throw new ArgumentException(
                $"Location {location.Code} does not belong to the selected warehouse.");
        }

        if (location.Warehouse is null || !location.Warehouse.IsActive)
        {
            throw new ArgumentException(
                "The selected warehouse does not exist or is inactive.");
        }

        if (!string.Equals(
            location.LocationType,
            "SELLABLE",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Location {location.Code} is not a SELLABLE location.");
        }
    }








    private static StockMovementResponseDto MapToResponse(
        StockMovement movement)
    {
        return new StockMovementResponseDto
        {
            Id = movement.Id,
            ReferenceNumber = movement.ReferenceNumber,
            MovementType = movement.MovementType,
            Status = movement.Status,

            SourceWarehouseId = movement.SourceWarehouseId,
            SourceWarehouseName = movement.SourceWarehouse?.Name,

            DestinationWarehouseId = movement.DestinationWarehouseId,
            DestinationWarehouseName = movement.DestinationWarehouse?.Name,

            ReversalOfMovementId = movement.ReversalOfMovementId,

            Reason = movement.Reason,
            Notes = movement.Notes,

            CreatedByUserId = movement.CreatedByUserId,
            CreatedByUserName = movement.CreatedByUser.FullName,

            PostedByUserId = movement.PostedByUserId,
            PostedByUserName = movement.PostedByUser?.FullName,

            CreatedAtUtc = movement.CreatedAtUtc,
            PostedAtUtc = movement.PostedAtUtc,

            Items = movement.Items.Select(item =>
                new StockMovementItemResponseDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.Product.Name,
                    ProductSku = item.Product.SKU,

                    SourceLocationId = item.SourceLocationId,
                    SourceLocationCode = item.SourceLocation?.Code,

                    DestinationLocationId = item.DestinationLocationId,
                    DestinationLocationCode = item.DestinationLocation?.Code,

                    Quantity = item.Quantity,
                    DispatchedQuantity = item.DispatchedQuantity,
                    ReceivedQuantity = item.ReceivedQuantity
                }).ToList()
        };
    }

    private static StockMovementListItemResponseDto MapToListItem(
        StockMovement movement)
    {
        return new StockMovementListItemResponseDto
        {
            Id = movement.Id,
            ReferenceNumber = movement.ReferenceNumber,
            MovementType = movement.MovementType,
            Status = movement.Status,

            SourceWarehouseId = movement.SourceWarehouseId,
            SourceWarehouseName = movement.SourceWarehouse?.Name,

            DestinationWarehouseId = movement.DestinationWarehouseId,
            DestinationWarehouseName = movement.DestinationWarehouse?.Name,

            ItemCount = movement.Items.Count,

            CreatedByUserId = movement.CreatedByUserId,
            CreatedByUserName = movement.CreatedByUser.FullName,

            CreatedAtUtc = movement.CreatedAtUtc,
            PostedAtUtc = movement.PostedAtUtc
        };
    }

}
