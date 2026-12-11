namespace TaskManagement.Application.Exceptions;

public sealed class ForbiddenException : Exception
{
    public ForbiddenException()
        : base(ErrorMessages.Forbidden)
    {
    }
}
