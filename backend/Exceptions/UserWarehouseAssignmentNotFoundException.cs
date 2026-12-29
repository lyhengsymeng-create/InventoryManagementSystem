namespace backend.Exceptions;

public sealed class UserWarehouseAssignmentNotFoundException
	: Exception
{
	public UserWarehouseAssignmentNotFoundException(int id)
		: base($"User warehouse assignment with ID {id} was not found.")
	{
	}
}