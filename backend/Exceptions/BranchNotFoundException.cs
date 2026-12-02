
namespace backend.Exceptions;

public sealed class BranchNotFoundException : Exception
{
    public BranchNotFoundException(int branchId)
        : base($"Branch with ID {branchId} was not found.")
    {
    }
}
