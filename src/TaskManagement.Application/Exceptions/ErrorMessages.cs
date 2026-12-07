namespace TaskManagement.Application.Exceptions;

public static class ErrorMessages
{
    public const string Validation = "One or more validation errors occurred.";
    public const string Forbidden = "You are not allowed to perform this action.";
    public const string Unauthorized = "Invalid email or password.";
    public const string NotFound = "The requested resource was not found.";
    public const string Unexpected = "An unexpected error occurred.";
}
