
namespace backend.Models;

public class InventoryBalance
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int WarehouseLocationId { get; set; }

    public decimal QuantityOnHand { get; set; }

    public decimal QuantityReserved { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Product Product { get; set; } = null!;

    public WarehouseLocation WarehouseLocation { get; set; } = null!;

    public decimal AvailableQuantity =>
        QuantityOnHand - QuantityReserved;
}
