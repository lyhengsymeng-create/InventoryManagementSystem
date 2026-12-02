
namespace backend.Exceptions;

public sealed class WarehouseCodeAlreadyExistsException : Exception
{
    public WarehouseCodeAlreadyExistsException()
        : base("A warehouse with this code already exists.")
    {
    }
}
