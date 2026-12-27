namespace backend.Exceptions;

public sealed class UserBranchAssignmentAlreadyExistsException : Exception
{
    public UserBranchAssignmentAlreadyExistsException()
        : base("The user already has an active assignment to this branch.")
    {
    }
}