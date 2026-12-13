namespace backend.Models;

public class StockReconciliation
{
    public int Id { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public int WarehouseLocationId { get; set; }

    public StockReconciliationStatus Status { get; set; }
        = StockReconciliationStatus.Draft;

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public int CreatedByUserId { get; set; }

    public int? PostedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? PostedAtUtc { get; set; }

    public WarehouseLocation WarehouseLocation { get; set; }  = null!;

    public User CreatedByUser { get; set; }  = null!;

    public User? PostedByUser { get; set; }

    public ICollection<StockReconciliationItem> Items { get; private set; }
        = new List<StockReconciliationItem>();
}