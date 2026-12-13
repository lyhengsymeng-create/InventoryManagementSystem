
namespace backend.Exceptions;

public sealed class StockReconciliationItemNotFoundException : Exception
{
    public StockReconciliationItemNotFoundException(
        int itemId,
        int reconciliationId)
        : base(
            $"Stock reconciliation item with ID {itemId} " +
            $"was not found in reconciliation {reconciliationId}.")
    {
    }
}
