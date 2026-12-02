namespace backend.Exceptions;

public sealed class InactiveWarehouseCannotBeAssignedException : Exception
{
    public InactiveWarehouseCannotBeAssignedException()
        : base("An inactive warehouse cannot receive branch assignments.")
    {
    }
}