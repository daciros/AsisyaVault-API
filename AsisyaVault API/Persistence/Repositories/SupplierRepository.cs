using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace AsisyaVault_API.Persistence.Repositories;

public interface ISupplierRepository
{
    Task<(IReadOnlyList<Supplier> Items, int TotalCount)> GetPagedAsync(SupplierFilterDto filter, CancellationToken ct);
    Task<Supplier?> GetByIdAsync(string id, CancellationToken ct);
    Task<Supplier?> GetByIdTrackedAsync(string id, CancellationToken ct);
    Task AddAsync(Supplier supplier, CancellationToken ct);
    Task BulkInsertAsync(IEnumerable<Supplier> suppliers, CancellationToken ct);
    Task UpdateAsync(Supplier supplier, CancellationToken ct);
    Task DeleteAsync(Supplier supplier, CancellationToken ct);
}

public class SupplierRepository : ISupplierRepository
{
    private readonly AsisyaVaultDbContext _context;

    public SupplierRepository(AsisyaVaultDbContext context) => _context = context;

    public async Task<(IReadOnlyList<Supplier> Items, int TotalCount)> GetPagedAsync(
        SupplierFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);
        var query = _context.Suppliers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(s =>
                EF.Functions.ILike(s.CompanyName, $"%{term}%") ||
                (s.ContactName != null && EF.Functions.ILike(s.ContactName, $"%{term}%")));
        }

        if (!string.IsNullOrWhiteSpace(filter.Country))
            query = query.Where(s => s.Country != null && EF.Functions.ILike(s.Country, $"%{filter.Country.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.City))
            query = query.Where(s => s.City != null && EF.Functions.ILike(s.City, $"%{filter.City.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.ContactTitle))
            query = query.Where(s => s.ContactTitle != null && EF.Functions.ILike(s.ContactTitle, $"%{filter.ContactTitle.Trim()}%"));

        var totalCount = await query.CountAsync(ct);

        var desc = string.Equals(filter.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "country" => desc ? query.OrderByDescending(s => s.Country) : query.OrderBy(s => s.Country),
            "city" => desc ? query.OrderByDescending(s => s.City) : query.OrderBy(s => s.City),
            "createdat" => desc ? query.OrderByDescending(s => s.CreatedAt) : query.OrderBy(s => s.CreatedAt),
            _ => desc ? query.OrderByDescending(s => s.CompanyName) : query.OrderBy(s => s.CompanyName)
        };

        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, totalCount);
    }

    public Task<Supplier?> GetByIdAsync(string id, CancellationToken ct) =>
        _context.Suppliers.AsNoTracking().FirstOrDefaultAsync(s => s.SupplierId == id, ct);

    public Task<Supplier?> GetByIdTrackedAsync(string id, CancellationToken ct) =>
        _context.Suppliers.FirstOrDefaultAsync(s => s.SupplierId == id, ct);

    public async Task AddAsync(Supplier supplier, CancellationToken ct)
    {
        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync(ct);
    }

    public async Task BulkInsertAsync(IEnumerable<Supplier> suppliers, CancellationToken ct)
    {
        if (_context.Database.GetDbConnection() is not NpgsqlConnection conn)
        {
            await _context.Suppliers.AddRangeAsync(suppliers, ct);
            await _context.SaveChangesAsync(ct);
            return;
        }

        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(ct);

        const string copySql = @"
            COPY ""Suppliers"" (""SupplierId"", ""CompanyName"", ""ContactName"", ""ContactTitle"", ""Address"", ""City"", ""Region"", ""PostalCode"", ""Country"", ""Phone"", ""Fax"", ""HomePage"", ""EncryptionKeyId"", ""CreatedAt"")
            FROM STDIN (FORMAT BINARY)";

        await using var writer = await conn.BeginBinaryImportAsync(copySql, ct);
        foreach (var s in suppliers)
        {
            await writer.StartRowAsync(ct);
            await writer.WriteAsync(s.SupplierId, NpgsqlDbType.Text, ct);
            await writer.WriteAsync(s.CompanyName, NpgsqlDbType.Text, ct);
            await WriteNullableTextAsync(writer, s.ContactName, ct);
            await WriteNullableTextAsync(writer, s.ContactTitle, ct);
            await WriteNullableTextAsync(writer, s.Address, ct);
            await WriteNullableTextAsync(writer, s.City, ct);
            await WriteNullableTextAsync(writer, s.Region, ct);
            await WriteNullableTextAsync(writer, s.PostalCode, ct);
            await WriteNullableTextAsync(writer, s.Country, ct);
            await WriteNullableTextAsync(writer, s.Phone, ct);
            await WriteNullableTextAsync(writer, s.Fax, ct);
            await WriteNullableTextAsync(writer, s.HomePage, ct);
            await writer.WriteAsync(s.EncryptionKeyId, NpgsqlDbType.Text, ct);
            await writer.WriteAsync(DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc), NpgsqlDbType.TimestampTz, ct);
        }

        await writer.CompleteAsync(ct);
    }

    private static Task WriteNullableTextAsync(NpgsqlBinaryImporter writer, string? value, CancellationToken ct) =>
        value is null ? writer.WriteNullAsync(ct) : writer.WriteAsync(value, NpgsqlDbType.Text, ct);

    public async Task UpdateAsync(Supplier supplier, CancellationToken ct)
    {
        _context.Suppliers.Update(supplier);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Supplier supplier, CancellationToken ct)
    {
        _context.Suppliers.Remove(supplier);
        await _context.SaveChangesAsync(ct);
    }
}
