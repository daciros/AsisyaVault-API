using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;

namespace AsisyaVault_API.Persistence.Repositories;

public interface ICategoryRepository
{
    Task<(IReadOnlyList<Category> Items, int TotalCount)> GetPagedAsync(CategoryFilterDto filter, CancellationToken ct);
    Task<Category?> GetByIdAsync(string id, CancellationToken ct);
    Task<Category?> GetByIdTrackedAsync(string id, CancellationToken ct);
    Task<Category?> GetByNameAsync(string name, CancellationToken ct);
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct);
    Task AddAsync(Category category, CancellationToken ct);
    Task UpdateAsync(Category category, CancellationToken ct);
    Task DeleteAsync(Category category, CancellationToken ct);
}
