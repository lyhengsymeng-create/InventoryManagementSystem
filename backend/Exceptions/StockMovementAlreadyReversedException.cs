namespace backend.Exceptions;

public sealed class StockMovementAlreadyReversedException : Exception
{
	public StockMovementAlreadyReversedException(int stockMovementId)
		: base(
			$"Stock movement with ID {stockMovementId} " +
			"has already been reversed.")
	{
	}
}