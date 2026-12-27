namespace backend.Exceptions;

public sealed class UserNotFoundException : Exception
{
    public UserNotFoundException(int userId)
        : base($"User with ID {userId} was not found.")
    {
    }
}