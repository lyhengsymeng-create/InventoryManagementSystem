
using backend.Models;

namespace backend.Services.Interfaces;

public interface IStockMovementPostingService
{
    Task ApplyStockChangesAsync(
        ICollection<StockMovementItem> items,
        int? expectedSourceWarehouseId,
        int? expectedDestinationWarehouseId,
        StockMovementType movementType,
        CancellationToken cancellationToken = default);
}
