
namespace backend.Models;

/// Represents one product line in a stock movement.
public class StockMovementItem
{
    public int Id { get; set; }

    public int StockMovementId { get; set; }

    public int ProductId { get; set; }

    public int? SourceLocationId { get; set; }

    public int? DestinationLocationId { get; set; }

    public decimal Quantity { get; set; }

    public decimal DispatchedQuantity { get; set; }

    public decimal ReceivedQuantity { get; set; }

    // Relationships
    public StockMovement StockMovement { get; set; } = null!;

    public Product Product { get; set; } = null!;

    public WarehouseLocation? SourceLocation { get; set; }

    public WarehouseLocation? DestinationLocation { get; set; }
}
