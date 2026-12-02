
namespace backend.Exceptions;

public sealed class WarehouseBranchAssignmentAlreadyExistsException
    : Exception
{
    public WarehouseBranchAssignmentAlreadyExistsException()
        : base("An active assignment already exists for this warehouse and branch.")
    {
    }
}
