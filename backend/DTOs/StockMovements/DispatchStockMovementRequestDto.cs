
namespace backend.DTOs.StockMovements;

public class DispatchStockMovementRequestDto
{
    public List<DispatchStockMovementItemRequestDto> Items { get; set; }
        = new();
}

public class DispatchStockMovementItemRequestDto
{
    public int StockMovementItemId { get; set; }

    public decimal Quantity { get; set; }
}
