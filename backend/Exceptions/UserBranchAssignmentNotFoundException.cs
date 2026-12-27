namespace backend.Exceptions;

public sealed class UserBranchAssignmentNotFoundException : Exception
{
    public UserBranchAssignmentNotFoundException(int id)
        : base($"User branch assignment with ID {id} was not found.")
    {
    }
}