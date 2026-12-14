using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Persistence.Repositories;

public interface ICustomerRepository
{
    Task<(IReadOnlyList<Customer> Items, int TotalCount)> GetPagedAsync(CustomerFilterDto filter, CancellationToken ct);
    Task<Customer?> GetByIdAsync(string id, CancellationToken ct);
    Task<Customer?> GetByIdTrackedAsync(string id, CancellationToken ct);
    Task AddAsync(Customer customer, CancellationToken ct);
    Task UpdateAsync(Customer customer, CancellationToken ct);
    Task DeleteAsync(Customer customer, CancellationToken ct);
}

public class CustomerRepository : ICustomerRepository
{
    private readonly AsisyaVaultDbContext _context;

    public CustomerRepository(AsisyaVaultDbContext context) => _context = context;

    public async Task<(IReadOnlyList<Customer> Items, int TotalCount)> GetPagedAsync(
        CustomerFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);
        var query = _context.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(c =>
                EF.Functions.ILike(c.CompanyName, $"%{term}%") ||
                (c.ContactName != null && EF.Functions.ILike(c.ContactName, $"%{term}%")));
        }

        if (!string.IsNullOrWhiteSpace(filter.Country))
            query = query.Where(c => c.Country != null && EF.Functions.ILike(c.Country, $"%{filter.Country.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.City))
            query = query.Where(c => c.City != null && EF.Functions.ILike(c.City, $"%{filter.City.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.Region))
            query = query.Where(c => c.Region != null && EF.Functions.ILike(c.Region, $"%{filter.Region.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.ContactTitle))
            query = query.Where(c => c.ContactTitle != null && EF.Functions.ILike(c.ContactTitle, $"%{filter.ContactTitle.Trim()}%"));

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "country" => desc ? query.OrderByDescending(c => c.Country) : query.OrderBy(c => c.Country),
            "city" => desc ? query.OrderByDescending(c => c.City) : query.OrderBy(c => c.City),
            "createdat" => desc ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => desc ? query.OrderByDescending(c => c.CompanyName) : query.OrderBy(c => c.CompanyName)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<Customer?> GetByIdAsync(string id, CancellationToken ct) =>
        _context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id, ct);

    public Task<Customer?> GetByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Customers.FirstOrDefaultAsync(c => c.CustomerId == id, ct);

    public async Task AddAsync(Customer customer, CancellationToken ct)
    {
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Customer customer, CancellationToken ct)
    {
        _context.Customers.Update(customer);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Customer customer, CancellationToken ct)
    {
        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync(ct);
    }
}
