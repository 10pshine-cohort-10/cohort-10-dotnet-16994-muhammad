namespace TaskManagement.Application.Exceptions;

public sealed record ExceptionMapping(
    int StatusCode,
    string Title,
    string Detail,
    IReadOnlyDictionary<string, string[]>? Errors = null);

public static class ExceptionMapper
{
    public static ExceptionMapping Map(Exception exception)
    {
        return exception switch
        {
            ValidationException validation => new ExceptionMapping(
                400,
                "Bad Request",
                ErrorMessages.Validation,
                validation.Errors.Count > 0 ? validation.Errors : null),
            ForbiddenException => new ExceptionMapping(
                403,
                "Forbidden",
                ErrorMessages.Forbidden),
            UnauthorizedException => new ExceptionMapping(
                401,
                "Unauthorized",
                ErrorMessages.Unauthorized),
            _ => new ExceptionMapping(
                500,
                "Internal Server Error",
                ErrorMessages.Unexpected)
        };
    }
}
