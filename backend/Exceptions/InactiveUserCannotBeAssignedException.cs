namespace backend.Exceptions;

public sealed class InactiveUserCannotBeAssignedException : Exception
{
    public InactiveUserCannotBeAssignedException()
        : base("An inactive user cannot be assigned to a branch.")
    {
    }
}