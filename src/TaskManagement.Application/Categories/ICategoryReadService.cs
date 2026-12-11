namespace TaskManagement.Application.Categories;

public interface ICategoryReadService
{
    Task<IReadOnlyList<CategoryReadModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken = default);
}
