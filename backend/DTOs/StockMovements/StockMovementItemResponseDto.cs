
namespace backend.DTOs.StockMovements;

public class StockMovementItemResponseDto
{
    public int Id { get; init; }

    public int ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string? ProductSku { get; init; }

    public int? SourceLocationId { get; init; }

    public string? SourceLocationCode { get; init; }

    public int? DestinationLocationId { get; init; }

    public string? DestinationLocationCode { get; init; }

    public decimal Quantity { get; init; }

    public decimal DispatchedQuantity { get; init; }

    public decimal ReceivedQuantity { get; init; }

    public decimal OutstandingQuantity =>
        DispatchedQuantity - ReceivedQuantity;
}
