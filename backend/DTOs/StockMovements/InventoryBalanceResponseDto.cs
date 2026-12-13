
namespace backend.DTOs.StockMovements;

public class InventoryBalanceResponseDto
{
    public int Id { get; init; }

    public int ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string? ProductSku { get; init; }

    public int WarehouseId { get; init; }

    public string WarehouseName { get; init; } = string.Empty;

    public int WarehouseLocationId { get; init; }

    public string WarehouseLocationCode { get; init; } = string.Empty;

    public string LocationType { get; init; } = string.Empty;

    public decimal QuantityOnHand { get; init; }

    public decimal QuantityReserved { get; init; }

    public decimal AvailableQuantity { get; init; }

    public DateTime UpdatedAtUtc { get; init; }
}
