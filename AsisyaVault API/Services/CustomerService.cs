using System.Diagnostics;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public interface ICustomerService
{
    Task<PagedResultDto<CustomerResponseDto>> GetPagedAsync(CustomerFilterDto filter, CancellationToken ct);
    Task<CustomerResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<CustomerResponseDto> CreateAsync(CreateCustomerDto dto, CancellationToken ct);
    Task<BulkImportResponseDto> BulkCreateAsync(IReadOnlyList<CreateCustomerDto> items, CancellationToken ct);
    Task<BulkImportResponseDto> BulkImportCsvAsync(Stream csvStream, CancellationToken ct);
    string GetCsvTemplate();
    Task<CustomerResponseDto?> UpdateAsync(string id, UpdateCustomerDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repo;

    public CustomerService(ICustomerRepository repo) => _repo = repo;

    public async Task<PagedResultDto<CustomerResponseDto>> GetPagedAsync(CustomerFilterDto filter, CancellationToken ct)
    {
        var (items, total) = await _repo.GetPagedAsync(filter, ct);
        return new PagedResultDto<CustomerResponseDto>(items.Select(Map).ToList(), total, Math.Max(1, filter.Page), Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<CustomerResponseDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<CustomerResponseDto> CreateAsync(CreateCustomerDto dto, CancellationToken ct)
    {
        var entity = new Customer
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
            EncryptionKeyId = "layer4:default"
        };
        await _repo.AddAsync(entity, ct);
        return Map(entity);
    }

    public async Task<BulkImportResponseDto> BulkCreateAsync(IReadOnlyList<CreateCustomerDto> items, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var now = DateTime.UtcNow;
        var errors = new List<string>();
        var validEntities = new List<Customer>(items.Count);

        for (var i = 0; i < items.Count; i++)
        {
            var dto = items[i];
            if (string.IsNullOrWhiteSpace(dto.CompanyName))
            {
                errors.Add($"Registro #{i + 1}: CompanyName es obligatorio.");
                continue;
            }

            validEntities.Add(new Customer
            {
                CustomerId = Guid.NewGuid().ToString(),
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
                EncryptionKeyId = "layer4:bulk",
                CreatedAt = now
            });
        }

        if (validEntities.Count > 0)
            await _repo.BulkInsertAsync(validEntities, ct);

        sw.Stop();
        return new BulkImportResponseDto(validEntities.Count, errors.Count, sw.ElapsedMilliseconds, errors);
    }

    public async Task<BulkImportResponseDto> BulkImportCsvAsync(Stream csvStream, CancellationToken ct)
    {
        var (_, rows) = await CsvHelperUtil.ParseAsync(csvStream, ct);
        var dtos = rows.Select(r => new CreateCustomerDto(
            CompanyName: CsvHelperUtil.GetOptional(r, "CompanyName", "Empresa") ?? string.Empty,
            ContactName: CsvHelperUtil.GetOptional(r, "ContactName", "Contacto"),
            ContactTitle: CsvHelperUtil.GetOptional(r, "ContactTitle", "Cargo"),
            Address: CsvHelperUtil.GetOptional(r, "Address", "Direccion"),
            City: CsvHelperUtil.GetOptional(r, "City", "Ciudad"),
            Region: CsvHelperUtil.GetOptional(r, "Region"),
            PostalCode: CsvHelperUtil.GetOptional(r, "PostalCode", "CodigoPostal"),
            Country: CsvHelperUtil.GetOptional(r, "Country", "Pais"),
            Phone: CsvHelperUtil.GetOptional(r, "Phone", "Telefono"),
            Fax: CsvHelperUtil.GetOptional(r, "Fax")
        )).ToList();

        return await BulkCreateAsync(dtos, ct);
    }

    public string GetCsvTemplate() =>
        string.Join("\n",
            "CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax",
            "TechNova Enterprises,Ana Martínez,Directora de Compras,Cra 7 #71-21,Bogotá,Cundinamarca,110231,Colombia,+57 601 5550303,",
            "Pacífico Retail Group,Jorge Herrera,Jefe de TI,Av. 6N #25-40,Cali,Valle del Cauca,760046,Colombia,+57 602 5550404,"
        ) + "\n";

    public async Task<CustomerResponseDto?> UpdateAsync(string id, UpdateCustomerDto dto, CancellationToken ct)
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

    private static CustomerResponseDto Map(Customer c) =>
        new(c.CustomerId, c.CompanyName, c.ContactName, c.ContactTitle, c.Address, c.City, c.Region, c.PostalCode, c.Country, c.Phone, c.Fax);
}
