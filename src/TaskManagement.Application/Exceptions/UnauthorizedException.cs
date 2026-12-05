namespace TaskManagement.Application.Exceptions;

public sealed class UnauthorizedException : Exception
{
    public UnauthorizedException()
        : base(ErrorMessages.Unauthorized)
    {
    }
}
