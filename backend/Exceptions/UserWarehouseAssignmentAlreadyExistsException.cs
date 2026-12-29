namespace backend.Exceptions;

public sealed class UserWarehouseAssignmentAlreadyExistsException
    : Exception
{
    public UserWarehouseAssignmentAlreadyExistsException()
        : base("An active assignment already exists for this user and warehouse.")
    {
    }
}
