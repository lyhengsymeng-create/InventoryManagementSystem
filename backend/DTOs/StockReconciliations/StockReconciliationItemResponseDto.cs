
namespace backend.DTOs.StockReconciliations;

public class StockReconciliationItemResponseDto
{
    public int Id { get; init; }

    public int ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string? ProductSku { get; init; }

    public decimal SystemQuantity { get; init; }

    public decimal? CountedQuantity { get; init; }

    public decimal? Variance { get; init; }

    public string? Notes { get; init; }
}
