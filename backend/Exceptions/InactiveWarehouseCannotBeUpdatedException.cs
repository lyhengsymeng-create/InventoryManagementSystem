
namespace backend.Exceptions;

public sealed class InactiveWarehouseCannotBeUpdatedException : Exception
{
    public InactiveWarehouseCannotBeUpdatedException()
        : base("An inactive warehouse cannot be updated.")
    {
    }
}
