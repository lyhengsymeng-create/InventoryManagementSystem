
namespace backend.Exceptions;

public sealed class InactiveBranchCannotOwnWarehouseException : Exception
{
    public InactiveBranchCannotOwnWarehouseException()
        : base("An inactive branch cannot own a warehouse.")
    {
    }
}
