using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Persistence.Repositories;

public interface IEmployeeRepository
{
    Task<(IReadOnlyList<Employee> Items, int TotalCount)> GetPagedAsync(EmployeeFilterDto filter, CancellationToken ct);
    Task<Employee?> GetByIdAsync(string id, CancellationToken ct);
    Task<Employee?> GetByIdTrackedAsync(string id, CancellationToken ct);
    Task AddAsync(Employee employee, CancellationToken ct);
    Task UpdateAsync(Employee employee, CancellationToken ct);
    Task DeleteAsync(Employee employee, CancellationToken ct);
}

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AsisyaVaultDbContext _context;

    public EmployeeRepository(AsisyaVaultDbContext context) => _context = context;

    public async Task<(IReadOnlyList<Employee> Items, int TotalCount)> GetPagedAsync(
        EmployeeFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);
        var query = _context.Employees.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(e =>
                EF.Functions.ILike(e.FirstName, $"%{term}%") ||
                EF.Functions.ILike(e.LastName, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(filter.Country))
            query = query.Where(e => e.Country != null && EF.Functions.ILike(e.Country, $"%{filter.Country.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.City))
            query = query.Where(e => e.City != null && EF.Functions.ILike(e.City, $"%{filter.City.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.Title))
            query = query.Where(e => e.Title != null && EF.Functions.ILike(e.Title, $"%{filter.Title.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.ReportsTo))
            query = query.Where(e => e.ReportsTo == filter.ReportsTo.Trim());

        if (filter.HireDateFrom.HasValue)
            query = query.Where(e => e.HireDate >= filter.HireDateFrom.Value);

        if (filter.HireDateTo.HasValue)
            query = query.Where(e => e.HireDate <= filter.HireDateTo.Value);

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "firstname" => desc ? query.OrderByDescending(e => e.FirstName) : query.OrderBy(e => e.FirstName),
            "hiredate" => desc ? query.OrderByDescending(e => e.HireDate) : query.OrderBy(e => e.HireDate),
            "country" => desc ? query.OrderByDescending(e => e.Country) : query.OrderBy(e => e.Country),
            _ => desc ? query.OrderByDescending(e => e.LastName) : query.OrderBy(e => e.LastName)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<Employee?> GetByIdAsync(string id, CancellationToken ct) =>
        _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmployeeId == id, ct);

    public Task<Employee?> GetByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == id, ct);

    public async Task AddAsync(Employee employee, CancellationToken ct)
    {
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Employee employee, CancellationToken ct)
    {
        _context.Employees.Update(employee);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Employee employee, CancellationToken ct)
    {
        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync(ct);
    }
}
