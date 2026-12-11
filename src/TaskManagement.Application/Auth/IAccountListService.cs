namespace TaskManagement.Application.Auth;

public interface IAccountListService
{
    Task<IReadOnlyList<AccountSummary>> ListAsync(CancellationToken cancellationToken = default);
}
