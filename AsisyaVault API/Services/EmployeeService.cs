using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public interface IEmployeeService
{
    Task<PagedResultDto<EmployeeResponseDto>> GetPagedAsync(EmployeeFilterDto filter, CancellationToken ct);
    Task<EmployeeResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<EmployeeResponseDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct);
    Task<EmployeeResponseDto?> UpdateAsync(string id, UpdateEmployeeDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _repo;

    public EmployeeService(IEmployeeRepository repo) => _repo = repo;

    public async Task<PagedResultDto<EmployeeResponseDto>> GetPagedAsync(EmployeeFilterDto filter, CancellationToken ct)
    {
        var (items, total) = await _repo.GetPagedAsync(filter, ct);
        return new PagedResultDto<EmployeeResponseDto>(items.Select(Map).ToList(), total, Math.Max(1, filter.Page), Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<EmployeeResponseDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<EmployeeResponseDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct)
    {
        var entity = new Employee
        {
            LastName = dto.LastName.Trim(),
            FirstName = dto.FirstName.Trim(),
            Title = dto.Title?.Trim(),
            TitleOfCourtesy = dto.TitleOfCourtesy?.Trim(),
            BirthDate = dto.BirthDate,
            HireDate = dto.HireDate,
            Address = dto.Address?.Trim(),
            City = dto.City?.Trim(),
            Region = dto.Region?.Trim(),
            PostalCode = dto.PostalCode?.Trim(),
            Country = dto.Country?.Trim(),
            HomePhone = dto.HomePhone?.Trim(),
            Extension = dto.Extension?.Trim(),
            Photo = DecodeBase64(dto.PhotoBase64),
            Notes = dto.Notes?.Trim(),
            ReportsTo = dto.ReportsTo,
            EncryptionKeyId = "layer4:default"
        };
        await _repo.AddAsync(entity, ct);
        return Map(entity);
    }

    public async Task<EmployeeResponseDto?> UpdateAsync(string id, UpdateEmployeeDto dto, CancellationToken ct)
    {
        var entity = await _repo.GetByIdTrackedAsync(id, ct);
        if (entity is null) return null;

        entity.LastName = dto.LastName.Trim();
        entity.FirstName = dto.FirstName.Trim();
        entity.Title = dto.Title?.Trim();
        entity.TitleOfCourtesy = dto.TitleOfCourtesy?.Trim();
        entity.BirthDate = dto.BirthDate;
        entity.HireDate = dto.HireDate;
        entity.Address = dto.Address?.Trim();
        entity.City = dto.City?.Trim();
        entity.Region = dto.Region?.Trim();
        entity.PostalCode = dto.PostalCode?.Trim();
        entity.Country = dto.Country?.Trim();
        entity.HomePhone = dto.HomePhone?.Trim();
        entity.Extension = dto.Extension?.Trim();
        if (dto.PhotoBase64 is not null)
            entity.Photo = DecodeBase64(dto.PhotoBase64);
        entity.Notes = dto.Notes?.Trim();
        entity.ReportsTo = dto.ReportsTo;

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

    private static byte[]? DecodeBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var clean = value.Contains(',') ? value[(value.IndexOf(',') + 1)..] : value;
        return Convert.FromBase64String(clean);
    }

    private static EmployeeResponseDto Map(Employee e) =>
        new(e.EmployeeId, e.LastName, e.FirstName, e.Title, e.TitleOfCourtesy, e.BirthDate, e.HireDate, e.City, e.Country, e.HomePhone, e.ReportsTo, e.Photo is not null ? Convert.ToBase64String(e.Photo) : null);
}
