namespace TaskManagement.Application.Exceptions;

public sealed class ValidationException : Exception
{
    public ValidationException()
        : base(ErrorMessages.Validation)
    {
    }

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base(ErrorMessages.Validation)
    {
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; } =
        new Dictionary<string, string[]>();
}
