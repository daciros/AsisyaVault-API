using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Persistence.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AsisyaVaultDbContext _context;

    public CategoryRepository(AsisyaVaultDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<Category> Items, int TotalCount)> GetPagedAsync(
        CategoryFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);

        var query = _context.Categories.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(c =>
                EF.Functions.ILike(c.CategoryName, $"%{term}%") ||
                (c.Description != null && EF.Functions.ILike(c.Description, $"%{term}%")));
        }

        if (filter.HasPicture.HasValue)
        {
            query = filter.HasPicture.Value
                ? query.Where(c => c.Picture != null)
                : query.Where(c => c.Picture == null);
        }

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "createdat" => desc ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => desc ? query.OrderByDescending(c => c.CategoryName) : query.OrderBy(c => c.CategoryName)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<Category?> GetByIdAsync(string id, CancellationToken ct) =>
        _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id, ct);

    public Task<Category?> GetByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Categories.FirstOrDefaultAsync(c => c.CategoryId == id, ct);

    public Task<Category?> GetByNameAsync(string name, CancellationToken ct) =>
        _context.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoryName.ToLower() == name.ToLower(), ct);

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct) =>
        await _context.Categories.AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .ToListAsync(ct);

    public async Task AddAsync(Category category, CancellationToken ct)
    {
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Category category, CancellationToken ct)
    {
        _context.Categories.Update(category);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Category category, CancellationToken ct)
    {
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync(ct);
    }
}
