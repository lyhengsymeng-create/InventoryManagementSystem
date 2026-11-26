namespace backend.Exceptions;

public sealed class ProductNotFoundException : Exception
{
    public ProductNotFoundException(int id) : base($"Product with ID {id} was not found.")
    {
    }
}