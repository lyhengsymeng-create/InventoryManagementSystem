namespace backend.Exceptions;

public sealed class DuplicateSkuException : Exception
{
    public DuplicateSkuException(string sku) : base($"Product SKU '{sku}' already exists.")
    {
    }
}