namespace backend.Exceptions;

public sealed class InvalidStockMovementStateException : Exception
{
    public InvalidStockMovementStateException(string message)
        : base(message)
    {
    }
}