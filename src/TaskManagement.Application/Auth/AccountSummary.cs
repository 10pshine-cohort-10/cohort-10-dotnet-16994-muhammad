namespace TaskManagement.Application.Auth;

public sealed record AccountSummary(Guid Id, string DisplayName, string Email, string Role);
