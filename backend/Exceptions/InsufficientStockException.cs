namespace backend.Exceptions;

public class InsufficientStockException : Exception
{
    public InsufficientStockException(
        int productId,
        int warehouseLocationId,
        decimal availableQuantity,
        decimal requestedQuantity)
        : base(
            $"Insufficient stock for Product ID {productId} " +
            $"at Warehouse Location ID {warehouseLocationId}. " +
            $"Available quantity: {availableQuantity}, " +
            $"requested quantity: {requestedQuantity}.")
    {
        ProductId = productId;
        WarehouseLocationId = warehouseLocationId;
        AvailableQuantity = availableQuantity;
        RequestedQuantity = requestedQuantity;
    }

    public int ProductId { get; }

    public int WarehouseLocationId { get; }

    public decimal AvailableQuantity { get; }

    public decimal RequestedQuantity { get; }
}