namespace backend.Exceptions;

public sealed  class StockMovementNotFoundException : Exception
{
    public StockMovementNotFoundException(int stockMovementId)
        : base($"Stock movement with ID {stockMovementId} was not found.")
    {
    }
}