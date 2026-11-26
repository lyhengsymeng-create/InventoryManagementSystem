
namespace backend.Exceptions;

public sealed class InvalidRegistrationException : Exception
{
    public InvalidRegistrationException(string message)
        : base(message)
    {
    }
}
