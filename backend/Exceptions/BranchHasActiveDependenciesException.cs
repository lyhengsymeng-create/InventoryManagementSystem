namespace backend.Exceptions;

public sealed class BranchHasActiveDependenciesException : Exception
{
    public BranchHasActiveDependenciesException()
        : base(
            "This branch cannot be deactivated while it has active warehouses or assignments.")
    {
    }
}