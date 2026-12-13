namespace backend.DTOs.StockMovements;

public class ReceiveStockMovementRequestDto
{
    public List<ReceiveStockMovementItemRequestDto> Items { get; set; }
        = new();
}

public class ReceiveStockMovementItemRequestDto
{
    public int StockMovementItemId { get; set; }

    public decimal Quantity { get; set; }
}