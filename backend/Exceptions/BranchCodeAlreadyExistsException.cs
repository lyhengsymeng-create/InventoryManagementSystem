namespace backend.Exceptions;

public sealed class BranchCodeAlreadyExistsException : Exception
{
	public BranchCodeAlreadyExistsException()
		: base("A branch with this code already exists.")
	{
	}
}