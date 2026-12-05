using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Seed;

public static class CategorySeedData
{
    public static readonly Guid WorkId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid PersonalId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid StudyId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static IReadOnlyList<Category> All { get; } =
    [
        new Category { Id = WorkId, Name = "Work" },
        new Category { Id = PersonalId, Name = "Personal" },
        new Category { Id = StudyId, Name = "Study" }
    ];
}
