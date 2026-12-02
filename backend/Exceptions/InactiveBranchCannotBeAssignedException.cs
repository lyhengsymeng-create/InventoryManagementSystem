namespace backend.Exceptions;

public sealed class InactiveBranchCannotBeAssignedException : Exception
{
    public InactiveBranchCannotBeAssignedException()
        : base("An inactive branch cannot be assigned to a warehouse.")
    {
    }
}