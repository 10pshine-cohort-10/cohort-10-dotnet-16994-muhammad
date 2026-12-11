using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Categories;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Infrastructure.Categories;

public sealed class CategoryReadService(AppDbContext dbContext) : ICategoryReadService
{
    public async Task<IReadOnlyList<CategoryReadModel>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new CategoryReadModel(category.Id, category.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        return dbContext.Categories.AsNoTracking()
            .AnyAsync(category => category.Id == categoryId, cancellationToken);
    }
}
