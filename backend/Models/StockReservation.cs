namespace backend.Models;

public class StockReservation
{
    public int Id { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public int ProductId { get; set; }

    public int WarehouseLocationId { get; set; }

    public decimal Quantity { get; set; }

    public decimal ReleasedQuantity { get; set; }

    public StockReservationStatus Status { get; set; }
        = StockReservationStatus.Active;

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Product Product { get; set; } = null!;

    public WarehouseLocation WarehouseLocation { get; set; } = null!;

    public User CreatedByUser { get; set; } = null!;

    public decimal RemainingQuantity => Quantity - ReleasedQuantity;
}