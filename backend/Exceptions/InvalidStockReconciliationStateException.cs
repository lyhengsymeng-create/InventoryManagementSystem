
namespace backend.Exceptions;

public sealed class InvalidStockReconciliationStateException : Exception
{
	public InvalidStockReconciliationStateException(string message)
		: base(message)
	{
	}
}
