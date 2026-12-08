using Microsoft.Extensions.Logging;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Auth;

public sealed class RegisterUserService(
    IUserAccountWriter userAccountWriter,
    ILogger<RegisterUserService> logger) : IRegisterUserService
{
    public const int MaxFullNameLength = 200;

    public async Task<RegisterUserResult> RegisterAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var fullName = request.FullName?.Trim() ?? string.Empty;
        var email = request.Email?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(fullName))
        {
            errors["FullName"] = ["Full name is required."];
        }
        else if (fullName.Length > MaxFullNameLength)
        {
            errors["FullName"] = [$"Full name must be {MaxFullNameLength} characters or fewer."];
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            errors["Email"] = ["Email is required."];
        }

        var passwordErrors = ValidatePassword(password);
        if (passwordErrors.Length > 0)
        {
            errors["Password"] = passwordErrors;
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var existing = await userAccountWriter.FindByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["Email"] = ["Email is already registered."]
            });
        }

        var account = await userAccountWriter.CreateUserAsync(
            email,
            fullName,
            password,
            cancellationToken);

        logger.LogInformation(
            "User registered {UserId} {Email}",
            account.Id,
            account.Email);

        return new RegisterUserResult(account.Id, account.Email, account.DisplayName);
    }

    private static string[] ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return ["Password is required."];
        }

        var failures = new List<string>();

        if (password.Length < 8)
        {
            failures.Add("Password must be at least 8 characters.");
        }

        if (!password.Any(char.IsUpper))
        {
            failures.Add("Password must include an uppercase letter.");
        }

        if (!password.Any(char.IsLower))
        {
            failures.Add("Password must include a lowercase letter.");
        }

        if (!password.Any(char.IsDigit))
        {
            failures.Add("Password must include a digit.");
        }

        if (password.All(char.IsLetterOrDigit))
        {
            failures.Add("Password must include a non-alphanumeric symbol.");
        }

        return failures.ToArray();
    }
}
