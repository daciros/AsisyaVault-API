using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public interface IShipperService
{
    Task<PagedResultDto<ShipperResponseDto>> GetPagedAsync(ShipperFilterDto filter, CancellationToken ct);
    Task<ShipperResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<ShipperResponseDto> CreateAsync(CreateShipperDto dto, CancellationToken ct);
    Task<ShipperResponseDto?> UpdateAsync(string id, UpdateShipperDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}

public class ShipperService : IShipperService
{
    private readonly IShipperRepository _repo;

    public ShipperService(IShipperRepository repo) => _repo = repo;

    public async Task<PagedResultDto<ShipperResponseDto>> GetPagedAsync(ShipperFilterDto filter, CancellationToken ct)
    {
        var (items, total) = await _repo.GetPagedAsync(filter, ct);
        return new PagedResultDto<ShipperResponseDto>(items.Select(Map).ToList(), total, Math.Max(1, filter.Page), Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<ShipperResponseDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<ShipperResponseDto> CreateAsync(CreateShipperDto dto, CancellationToken ct)
    {
        var entity = new Shipper
        {
            CompanyName = dto.CompanyName.Trim(),
            Phone = dto.Phone?.Trim(),
            EncryptionKeyId = "layer4:default"
        };
        await _repo.AddAsync(entity, ct);
        return Map(entity);
    }

    public async Task<ShipperResponseDto?> UpdateAsync(string id, UpdateShipperDto dto, CancellationToken ct)
    {
        var entity = await _repo.GetByIdTrackedAsync(id, ct);
        if (entity is null) return null;

        entity.CompanyName = dto.CompanyName.Trim();
        entity.Phone = dto.Phone?.Trim();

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

    private static ShipperResponseDto Map(Shipper s) => new(s.ShipperId, s.CompanyName, s.Phone);
}
