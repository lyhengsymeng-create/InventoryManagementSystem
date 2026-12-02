
namespace backend.Exceptions;

public sealed class WarehouseHasActiveDependenciesException : Exception
{
    public WarehouseHasActiveDependenciesException()
        : base(
            "This warehouse cannot be deactivated while it has active assignments, active locations, or remaining inventory.")
    {
    }
}
