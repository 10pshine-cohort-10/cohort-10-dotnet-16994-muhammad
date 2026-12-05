namespace TaskManagement.Application.Auth;

public sealed record RegisterUserResult(Guid Id, string Email, string DisplayName);
