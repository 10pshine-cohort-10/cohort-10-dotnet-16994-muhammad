namespace TaskManagement.Application.Auth;

public sealed record RegisterUserRequest(string FullName, string Email, string Password);
