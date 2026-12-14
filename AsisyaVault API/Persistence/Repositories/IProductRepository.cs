using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;

namespace AsisyaVault_API.Persistence.Repositories;

public interface IProductRepository
{
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(ProductFilterDto filter, CancellationToken ct);
    Task<Product?> GetByIdWithCategoryAsync(string id, CancellationToken ct);
    Task<Product?> GetByIdTrackedAsync(string id, CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    Task UpdateAsync(Product product, CancellationToken ct);
    Task DeleteAsync(Product product, CancellationToken ct);
    Task BulkInsertProductsAsync(IEnumerable<Product> products, CancellationToken ct);
}
