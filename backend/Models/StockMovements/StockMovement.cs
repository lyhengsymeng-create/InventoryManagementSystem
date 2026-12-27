
namespace backend.Models;

public class StockMovement
{
    public int Id { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public StockMovementType MovementType { get; set; }
        = StockMovementType.Undefined;

    public StockMovementStatus Status { get; set; }
        = StockMovementStatus.Draft;

    public int? SourceWarehouseId { get; set; }

    public int? DestinationWarehouseId { get; set; }

    public int? ReversalOfMovementId { get; set; }

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public int CreatedByUserId { get; set; }

    public int? PostedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? PostedAtUtc { get; set; }

    // Warehouse relationships
    public Warehouse? SourceWarehouse { get; set; }

    public Warehouse? DestinationWarehouse { get; set; }

    // Reversal relationship
    public StockMovement? ReversalOfMovement { get; set; }

    public StockMovement? ReversalMovement { get; set; }

    // User relationships
    public User CreatedByUser { get; set; } = null!;

    public User? PostedByUser { get; set; }

    // Movement items
    public ICollection<StockMovementItem> Items { get; private set; }
        = new List<StockMovementItem>();
}
