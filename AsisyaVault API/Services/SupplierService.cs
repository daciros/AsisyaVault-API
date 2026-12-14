using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public interface ISupplierService
{
    Task<PagedResultDto<SupplierResponseDto>> GetPagedAsync(SupplierFilterDto filter, CancellationToken ct);
    Task<SupplierResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<SupplierResponseDto> CreateAsync(CreateSupplierDto dto, CancellationToken ct);
    Task<SupplierResponseDto?> UpdateAsync(string id, UpdateSupplierDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}

public class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _repo;

    public SupplierService(ISupplierRepository repo) => _repo = repo;

    public async Task<PagedResultDto<SupplierResponseDto>> GetPagedAsync(SupplierFilterDto filter, CancellationToken ct)
    {
        var (items, total) = await _repo.GetPagedAsync(filter, ct);
        return new PagedResultDto<SupplierResponseDto>(items.Select(Map).ToList(), total, Math.Max(1, filter.Page), Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<SupplierResponseDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<SupplierResponseDto> CreateAsync(CreateSupplierDto dto, CancellationToken ct)
    {
        var entity = new Supplier
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactName = dto.ContactName?.Trim(),
            ContactTitle = dto.ContactTitle?.Trim(),
            Address = dto.Address?.Trim(),
            City = dto.City?.Trim(),
            Region = dto.Region?.Trim(),
            PostalCode = dto.PostalCode?.Trim(),
            Country = dto.Country?.Trim(),
            Phone = dto.Phone?.Trim(),
            Fax = dto.Fax?.Trim(),
            HomePage = dto.HomePage?.Trim(),
            EncryptionKeyId = "layer4:default"
        };
        await _repo.AddAsync(entity, ct);
        return Map(entity);
    }

    public async Task<SupplierResponseDto?> UpdateAsync(string id, UpdateSupplierDto dto, CancellationToken ct)
    {
        var entity = await _repo.GetByIdTrackedAsync(id, ct);
        if (entity is null) return null;

        entity.CompanyName = dto.CompanyName.Trim();
        entity.ContactName = dto.ContactName?.Trim();
        entity.ContactTitle = dto.ContactTitle?.Trim();
        entity.Address = dto.Address?.Trim();
        entity.City = dto.City?.Trim();
        entity.Region = dto.Region?.Trim();
        entity.PostalCode = dto.PostalCode?.Trim();
        entity.Country = dto.Country?.Trim();
        entity.Phone = dto.Phone?.Trim();
        entity.Fax = dto.Fax?.Trim();
        entity.HomePage = dto.HomePage?.Trim();

        await _repo.UpdateAsync(entity, ct);
        return Map(entity);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdTrackedAsync(id, ct);
        if (entity is null) return false;
        await _repo.DeleteAsync(entity, ct);
        return true;
    }

    private static SupplierResponseDto Map(Supplier s) =>
        new(s.SupplierId, s.CompanyName, s.ContactName, s.ContactTitle, s.Address, s.City, s.Region, s.PostalCode, s.Country, s.Phone, s.Fax, s.HomePage);
}
