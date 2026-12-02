namespace backend.Exceptions;

public sealed class WarehouseBranchAssignmentNotFoundException
    : Exception
{
    public WarehouseBranchAssignmentNotFoundException(int id)
        : base($"Warehouse branch assignment with ID {id} was not found.")
    {
    }
}