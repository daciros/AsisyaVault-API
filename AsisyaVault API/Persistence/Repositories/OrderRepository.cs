using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Persistence.Repositories;

public interface IOrderRepository
{
    Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedOrdersAsync(OrderFilterDto filter, CancellationToken ct);
    Task<Order?> GetOrderByIdWithDetailsAsync(string id, CancellationToken ct);
    Task<Order?> GetOrderByIdTrackedAsync(string id, CancellationToken ct);
    Task AddOrderAsync(Order order, CancellationToken ct);
    Task UpdateOrderAsync(Order order, CancellationToken ct);
    Task DeleteOrderAsync(Order order, CancellationToken ct);

    Task<(IReadOnlyList<OrderDetail> Items, int TotalCount)> GetPagedDetailsAsync(OrderDetailFilterDto filter, CancellationToken ct);
    Task<OrderDetail?> GetDetailTrackedAsync(string orderId, string productId, CancellationToken ct);
    Task AddDetailAsync(OrderDetail detail, CancellationToken ct);
    Task UpdateDetailAsync(OrderDetail detail, CancellationToken ct);
    Task DeleteDetailAsync(OrderDetail detail, CancellationToken ct);
}

public class OrderRepository : IOrderRepository
{
    private readonly AsisyaVaultDbContext _context;

    public OrderRepository(AsisyaVaultDbContext context) => _context = context;

    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedOrdersAsync(
        OrderFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);

        var query = _context.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Employee)
            .Include(o => o.Shipper)
            .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(o =>
                (o.ShipName != null && EF.Functions.ILike(o.ShipName, $"%{term}%")) ||
                (o.ShipCity != null && EF.Functions.ILike(o.ShipCity, $"%{term}%")) ||
                (o.Customer != null && EF.Functions.ILike(o.Customer.CompanyName, $"%{term}%")));
        }

        if (!string.IsNullOrWhiteSpace(filter.CustomerId))
            query = query.Where(o => o.CustomerId == filter.CustomerId.Trim());

        if (!string.IsNullOrWhiteSpace(filter.EmployeeId))
            query = query.Where(o => o.EmployeeId == filter.EmployeeId.Trim());

        if (!string.IsNullOrWhiteSpace(filter.ShipVia))
            query = query.Where(o => o.ShipVia == filter.ShipVia.Trim());

        if (!string.IsNullOrWhiteSpace(filter.ShipCountry))
            query = query.Where(o => o.ShipCountry != null && EF.Functions.ILike(o.ShipCountry, $"%{filter.ShipCountry.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.ShipCity))
            query = query.Where(o => o.ShipCity != null && EF.Functions.ILike(o.ShipCity, $"%{filter.ShipCity.Trim()}%"));

        if (filter.OrderDateFrom.HasValue)
            query = query.Where(o => o.OrderDate >= filter.OrderDateFrom.Value);

        if (filter.OrderDateTo.HasValue)
            query = query.Where(o => o.OrderDate <= filter.OrderDateTo.Value);

        if (filter.MinFreight.HasValue)
            query = query.Where(o => o.Freight >= filter.MinFreight.Value);

        if (filter.MaxFreight.HasValue)
            query = query.Where(o => o.Freight <= filter.MaxFreight.Value);

        if (filter.Shipped.HasValue)
        {
            query = filter.Shipped.Value
                ? query.Where(o => o.ShippedDate != null)
                : query.Where(o => o.ShippedDate == null);
        }

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "freight" => desc ? query.OrderByDescending(o => o.Freight) : query.OrderBy(o => o.Freight),
            "shipcountry" => desc ? query.OrderByDescending(o => o.ShipCountry) : query.OrderBy(o => o.ShipCountry),
            "shippeddate" => desc ? query.OrderByDescending(o => o.ShippedDate) : query.OrderBy(o => o.ShippedDate),
            _ => desc ? query.OrderByDescending(o => o.OrderDate) : query.OrderByDescending(o => o.CreatedAt)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<Order?> GetOrderByIdWithDetailsAsync(string id, CancellationToken ct) =>
        _context.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Employee)
            .Include(o => o.Shipper)
            .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
            .FirstOrDefaultAsync(o => o.OrderId == id, ct);

    public Task<Order?> GetOrderByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Orders
            .Include(o => o.OrderDetails)
            .FirstOrDefaultAsync(o => o.OrderId == id, ct);

    public async Task AddOrderAsync(Order order, CancellationToken ct)
    {
        _context.Orders.Add(order);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateOrderAsync(Order order, CancellationToken ct)
    {
        _context.Orders.Update(order);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteOrderAsync(Order order, CancellationToken ct)
    {
        _context.Orders.Remove(order);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<(IReadOnlyList<OrderDetail> Items, int TotalCount)> GetPagedDetailsAsync(
        OrderDetailFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);

        var query = _context.OrderDetails
            .AsNoTracking()
            .Include(od => od.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.OrderId))
            query = query.Where(od => od.OrderId == filter.OrderId.Trim());

        if (!string.IsNullOrWhiteSpace(filter.ProductId))
            query = query.Where(od => od.ProductId == filter.ProductId.Trim());

        if (!string.IsNullOrWhiteSpace(filter.ProductSearch))
            query = query.Where(od => EF.Functions.ILike(od.Product.ProductName, $"%{filter.ProductSearch.Trim()}%"));

        if (filter.MinUnitPrice.HasValue)
            query = query.Where(od => od.UnitPrice >= filter.MinUnitPrice.Value);

        if (filter.MaxUnitPrice.HasValue)
            query = query.Where(od => od.UnitPrice <= filter.MaxUnitPrice.Value);

        if (filter.MinQuantity.HasValue)
            query = query.Where(od => od.Quantity >= filter.MinQuantity.Value);

        if (filter.MaxQuantity.HasValue)
            query = query.Where(od => od.Quantity <= filter.MaxQuantity.Value);

        if (filter.HasDiscount.HasValue)
        {
            query = filter.HasDiscount.Value
                ? query.Where(od => od.Discount > 0)
                : query.Where(od => od.Discount == 0);
        }

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "unitprice" => desc ? query.OrderByDescending(od => od.UnitPrice) : query.OrderBy(od => od.UnitPrice),
            "quantity" => desc ? query.OrderByDescending(od => od.Quantity) : query.OrderBy(od => od.Quantity),
            "discount" => desc ? query.OrderByDescending(od => od.Discount) : query.OrderBy(od => od.Discount),
            _ => desc ? query.OrderByDescending(od => od.CreatedAt) : query.OrderByDescending(od => od.CreatedAt)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<OrderDetail?> GetDetailTrackedAsync(string orderId, string productId, CancellationToken ct) =>
        _context.OrderDetails.FirstOrDefaultAsync(od => od.OrderId == orderId && od.ProductId == productId, ct);

    public async Task AddDetailAsync(OrderDetail detail, CancellationToken ct)
    {
        _context.OrderDetails.Add(detail);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateDetailAsync(OrderDetail detail, CancellationToken ct)
    {
        _context.OrderDetails.Update(detail);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteDetailAsync(OrderDetail detail, CancellationToken ct)
    {
        _context.OrderDetails.Remove(detail);
        await _context.SaveChangesAsync(ct);
    }
}
