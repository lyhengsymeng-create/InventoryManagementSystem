namespace backend.Models;

public class StockReconciliationItem
{
    public int Id { get; set; }

    public int StockReconciliationId { get; set; }

    public int ProductId { get; set; }

    public decimal SystemQuantity { get; set; }

    public decimal? CountedQuantity { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public StockReconciliation StockReconciliation { get; set; }
        = null!;

    public Product Product { get; set; }
        = null!;

    public decimal? Variance => CountedQuantity.HasValue
            ? CountedQuantity.Value - SystemQuantity
            : null;
}