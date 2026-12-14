using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace AsisyaVault_API.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AsisyaVaultDbContext _context;

    public ProductRepository(AsisyaVaultDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        ProductFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);

        var query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(p => EF.Functions.ILike(p.ProductName, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var cat = filter.Category.Trim();
            query = query.Where(p =>
                p.CategoryId == cat ||
                (p.Category != null && EF.Functions.ILike(p.Category.CategoryName, cat)));
        }

        if (!string.IsNullOrWhiteSpace(filter.SupplierId))
            query = query.Where(p => p.SupplierId == filter.SupplierId.Trim());

        if (filter.MinPrice.HasValue)
            query = query.Where(p => p.UnitPrice >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(p => p.UnitPrice <= filter.MaxPrice.Value);

        if (filter.Discontinued.HasValue)
            query = query.Where(p => p.Discontinued == filter.Discontinued.Value);

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "productname" => desc ? query.OrderByDescending(p => p.ProductName) : query.OrderBy(p => p.ProductName),
            "unitprice" => desc ? query.OrderByDescending(p => p.UnitPrice) : query.OrderBy(p => p.UnitPrice),
            "unitsinstock" => desc ? query.OrderByDescending(p => p.UnitsInStock) : query.OrderBy(p => p.UnitsInStock),
            _ => desc ? query.OrderByDescending(p => p.CreatedAt) : query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.ProductName)
        };

        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public Task<Product?> GetByIdWithCategoryAsync(string id, CancellationToken ct) =>
        _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.ProductId == id, ct);

    public Task<Product?> GetByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Products.FirstOrDefaultAsync(p => p.ProductId == id, ct);

    public async Task AddAsync(Product product, CancellationToken ct)
    {
        _context.Products.Add(product);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Product product, CancellationToken ct)
    {
        _context.Products.Update(product);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Product product, CancellationToken ct)
    {
        _context.Products.Remove(product);
        await _context.SaveChangesAsync(ct);
    }

    public async Task BulkInsertProductsAsync(IEnumerable<Product> products, CancellationToken ct)
    {
        var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(ct);

        const string copySql = @"
            COPY ""Products"" (""ProductId"", ""ProductName"", ""CategoryId"", ""UnitPrice"", ""UnitsInStock"", ""UnitsOnOrder"", ""ReorderLevel"", ""Discontinued"", ""EncryptionKeyId"", ""CreatedAt"")
            FROM STDIN (FORMAT BINARY)";

        await using var writer = await conn.BeginBinaryImportAsync(copySql, ct);
        foreach (var p in products)
        {
            await writer.StartRowAsync(ct);
            await writer.WriteAsync(p.ProductId, NpgsqlDbType.Text, ct);
            await writer.WriteAsync(p.ProductName, NpgsqlDbType.Text, ct);
            await writer.WriteAsync(p.CategoryId, NpgsqlDbType.Text, ct);
            await writer.WriteAsync(p.UnitPrice ?? 0m, NpgsqlDbType.Numeric, ct);
            await writer.WriteAsync(p.UnitsInStock ?? (short)0, NpgsqlDbType.Smallint, ct);
            await writer.WriteAsync(p.UnitsOnOrder ?? (short)0, NpgsqlDbType.Smallint, ct);
            await writer.WriteAsync(p.ReorderLevel ?? (short)0, NpgsqlDbType.Smallint, ct);
            await writer.WriteAsync(p.Discontinued, NpgsqlDbType.Boolean, ct);
            await writer.WriteAsync(p.EncryptionKeyId, NpgsqlDbType.Text, ct);
            await writer.WriteAsync(p.CreatedAt, NpgsqlDbType.TimestampTz, ct);
        }
        await writer.CompleteAsync(ct);
    }
}
