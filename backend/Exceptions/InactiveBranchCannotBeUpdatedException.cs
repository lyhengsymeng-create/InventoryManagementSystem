
namespace backend.Exceptions;

public sealed class InactiveBranchCannotBeUpdatedException
    : Exception
{
    public InactiveBranchCannotBeUpdatedException()
        : base("An inactive branch cannot be updated.")
    {
    }
}
