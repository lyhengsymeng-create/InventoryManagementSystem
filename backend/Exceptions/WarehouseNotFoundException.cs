namespace backend.Exceptions;

public sealed class WarehouseNotFoundException : Exception
{
    public WarehouseNotFoundException(int id)
        : base($"Warehouse with ID {id} was not found.")
    {
    }
}