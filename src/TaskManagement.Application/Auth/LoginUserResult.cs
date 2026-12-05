namespace TaskManagement.Application.Auth;

public sealed record LoginUserResult(string AccessToken, int ExpiresInSeconds);
