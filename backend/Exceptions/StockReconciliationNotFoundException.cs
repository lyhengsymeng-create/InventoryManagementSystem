
namespace backend.Exceptions;

public sealed class StockReconciliationNotFoundException : Exception
{
    public StockReconciliationNotFoundException(int reconciliationId)
        : base(
            $"Stock reconciliation with ID {reconciliationId} was not found.")
    {
    }
}
