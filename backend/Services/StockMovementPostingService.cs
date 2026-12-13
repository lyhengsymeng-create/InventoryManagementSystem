
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class StockMovementPostingService
    : IStockMovementPostingService
{
    private readonly IStockMovementRepository _repository;

    public StockMovementPostingService(
        IStockMovementRepository repository)
    {
        // not null of repository
        ArgumentNullException.ThrowIfNull(repository);

        _repository = repository;
    }

    public async Task ApplyStockChangesAsync(
        ICollection<StockMovementItem> items,
        int? expectedSourceWarehouseId,
        int? expectedDestinationWarehouseId,
        StockMovementType movementType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
        {
            throw new ArgumentException(
                "A stock movement must contain at least one item.",
                nameof(items));
        }

        var isConditionTransfer =
            movementType == StockMovementType.StockConditionTransfer;

        // 1. Validate and map each location to its expected warehouse.
        var expectedWarehouseByLocation =  new Dictionary<int, int>();

        foreach (var item in items)
        {
            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    "Movement item quantity must be greater than zero.");
            }

            if (item.SourceLocationId.HasValue)
            {
                if (!expectedSourceWarehouseId.HasValue)
                {
                    throw new ArgumentException(
                        "Source warehouse is required for source locations.");
                }

                AddExpectedWarehouse(
                    expectedWarehouseByLocation,
                    item.SourceLocationId.Value,
                    expectedSourceWarehouseId.Value);
            }

            if (item.DestinationLocationId.HasValue)
            {
                if (!expectedDestinationWarehouseId.HasValue)
                {
                    throw new ArgumentException(
                        "Destination warehouse is required for destination locations.");
                }

                AddExpectedWarehouse(
                    expectedWarehouseByLocation,
                    item.DestinationLocationId.Value,
                    expectedDestinationWarehouseId.Value);
            }

            if (!item.SourceLocationId.HasValue &&
                !item.DestinationLocationId.HasValue)
            {
                throw new ArgumentException(
                    "A movement item must have a source or destination location.");
            }
        }

        // 2. Lock locations in ascending ID order.
        var locationIds = expectedWarehouseByLocation.Keys
            .OrderBy(id => id)
            .ToArray();

        var lockedLocationIds =
            await _repository.LockWarehouseLocationsForUpdateAsync(
                locationIds,
                cancellationToken);

        if (lockedLocationIds.Count != locationIds.Length ||
            !locationIds.All(lockedLocationIds.Contains))
        {
            throw new ArgumentException(
                "One or more warehouse locations do not exist.");
        }

        // 3. Revalidate locations after acquiring locks.
        foreach (var entry in expectedWarehouseByLocation)
        {
            var locationId = entry.Key;
            var expectedWarehouseId = entry.Value;

            var location =
                await _repository.GetWarehouseLocationByIdAsync(
                    locationId,
                    cancellationToken);

            if (location is null ||
                !location.IsActive ||
                location.Warehouse is null ||
                !location.Warehouse.IsActive ||
                location.WarehouseId != expectedWarehouseId)
            {
                throw new ArgumentException(
                    $"Warehouse location {locationId} is unavailable or does not belong to the expected warehouse.");
            }

            var locationTypeIsValid = isConditionTransfer
                ? string.Equals(
                    location.LocationType,
                    WarehouseLocationTypes.SELLABLE,
                    StringComparison.OrdinalIgnoreCase)
                  || string.Equals(
                    location.LocationType,
                    WarehouseLocationTypes.DAMAGED,
                    StringComparison.OrdinalIgnoreCase)
                  || string.Equals(
                    location.LocationType,
                    WarehouseLocationTypes.QUARANTINE,
                    StringComparison.OrdinalIgnoreCase)
                : string.Equals(
                    location.LocationType,
                    WarehouseLocationTypes.SELLABLE,
                    StringComparison.OrdinalIgnoreCase);

            if (!locationTypeIsValid)
            {
                throw new ArgumentException(
                    $"Warehouse location {locationId} has an invalid location type for this movement.");
            }
        }

        // 4. Calculate net stock change per Product + Location.
        var stockChanges =
            new Dictionary<(int ProductId, int LocationId), decimal>();

        foreach (var item in items)
        {
            if (item.SourceLocationId.HasValue)
            {
                var key = (
                    item.ProductId,
                    item.SourceLocationId.Value);

                stockChanges[key] =
                    stockChanges.GetValueOrDefault(key) - item.Quantity;
            }

            if (item.DestinationLocationId.HasValue)
            {
                var key = (
                    item.ProductId,
                    item.DestinationLocationId.Value);

                stockChanges[key] =
                    stockChanges.GetValueOrDefault(key) + item.Quantity;
            }
        }

        // 5. Lock affected inventory balances in deterministic order.
        var orderedKeys = stockChanges.Keys
            .OrderBy(key => key.ProductId)
            .ThenBy(key => key.LocationId)
            .ToArray();

        var balances =
            new Dictionary<
                (int ProductId, int LocationId),
                InventoryBalance?>();

        foreach (var key in orderedKeys)
        {
            await _repository.LockInventoryBalanceForUpdateAsync(
                key.ProductId,
                key.LocationId,
                cancellationToken);

            var balance =
                await _repository.GetInventoryBalanceAsync(
                    key.ProductId,
                    key.LocationId,
                    cancellationToken);

            balances[key] = balance;
        }

        // 6. Validate all stock deductions
        // before changing any balance.
        foreach (var key in orderedKeys)
        {
            var change = stockChanges[key];

            if (change >= 0)
            {
                continue;
            }

            var balance = balances[key];

            if (balance is null)
            {
                throw new InvalidStockMovementStateException(
                    $"Insufficient stock for product {key.ProductId} at location {key.LocationId}.");
            }

            var newQuantityOnHand =
                balance.QuantityOnHand + change;

            if (newQuantityOnHand < 0)
            {
                throw new InvalidStockMovementStateException(
                    $"Insufficient stock for product {key.ProductId} at location {key.LocationId}.");
            }

            // Never consume reserved stock.
            if (newQuantityOnHand < balance.QuantityReserved)
            {
                throw new InvalidStockMovementStateException(
                    $"The stock change would reduce available stock below the reserved quantity for product {key.ProductId} at location {key.LocationId}.");
            }
        }

        // 7. Apply all stock changes.
        var now = DateTime.UtcNow;

        foreach (var key in orderedKeys)
        {
            var change = stockChanges[key];

            if (change == 0)
            {
                continue;
            }

            var balance = balances[key];

            if (balance is null)
            {
                if (change < 0)
                {
                    throw new InvalidStockMovementStateException(
                        $"Insufficient stock for product {key.ProductId} at location {key.LocationId}.");
                }

                balance = new InventoryBalance
                {
                    ProductId = key.ProductId,
                    WarehouseLocationId = key.LocationId,
                    QuantityOnHand = change,
                    QuantityReserved = 0,
                    UpdatedAtUtc = now
                };

                await _repository.AddInventoryBalanceAsync(
                    balance,
                    cancellationToken);
            }
            else
            {
                balance.QuantityOnHand += change;
                balance.UpdatedAtUtc = now;
            }
        }
    }

    private static void AddExpectedWarehouse(
        IDictionary<int, int> expectedWarehouseByLocation,
        int locationId,
        int expectedWarehouseId)
    {
        if (expectedWarehouseByLocation.TryGetValue(
                locationId,
                out var existingWarehouseId))
        {
            if (existingWarehouseId != expectedWarehouseId)
            {
                throw new ArgumentException(
                    $"Location {locationId} cannot belong to two different warehouses in the same movement.");
            }

            return;
        }

        expectedWarehouseByLocation.Add(
            locationId,
            expectedWarehouseId);
    }
}
