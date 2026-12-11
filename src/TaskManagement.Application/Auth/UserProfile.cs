namespace TaskManagement.Application.Auth;

public sealed record UserProfile(Guid Id, string DisplayName, string Email, string Role);
