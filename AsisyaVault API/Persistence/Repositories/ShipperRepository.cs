using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Persistence.Repositories;

public interface IShipperRepository
{
    Task<(IReadOnlyList<Shipper> Items, int TotalCount)> GetPagedAsync(ShipperFilterDto filter, CancellationToken ct);
    Task<Shipper?> GetByIdAsync(string id, CancellationToken ct);
    Task<Shipper?> GetByIdTrackedAsync(string id, CancellationToken ct);
    Task AddAsync(Shipper shipper, CancellationToken ct);
    Task UpdateAsync(Shipper shipper, CancellationToken ct);
    Task DeleteAsync(Shipper shipper, CancellationToken ct);
}

public class ShipperRepository : IShipperRepository
{
    private readonly AsisyaVaultDbContext _context;

    public ShipperRepository(AsisyaVaultDbContext context) => _context = context;

    public async Task<(IReadOnlyList<Shipper> Items, int TotalCount)> GetPagedAsync(
        ShipperFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);
        var query = _context.Shippers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(s => EF.Functions.ILike(s.CompanyName, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(filter.Phone))
            query = query.Where(s => s.Phone != null && EF.Functions.ILike(s.Phone, $"%{filter.Phone.Trim()}%"));

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "createdat" => desc ? query.OrderByDescending(s => s.CreatedAt) : query.OrderBy(s => s.CreatedAt),
            _ => desc ? query.OrderByDescending(s => s.CompanyName) : query.OrderBy(s => s.CompanyName)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<Shipper?> GetByIdAsync(string id, CancellationToken ct) =>
        _context.Shippers.AsNoTracking().FirstOrDefaultAsync(s => s.ShipperId == id, ct);

    public Task<Shipper?> GetByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Shippers.FirstOrDefaultAsync(s => s.ShipperId == id, ct);

    public async Task AddAsync(Shipper shipper, CancellationToken ct)
    {
        _context.Shippers.Add(shipper);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Shipper shipper, CancellationToken ct)
    {
        _context.Shippers.Update(shipper);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Shipper shipper, CancellationToken ct)
    {
        _context.Shippers.Remove(shipper);
        await _context.SaveChangesAsync(ct);
    }
}
