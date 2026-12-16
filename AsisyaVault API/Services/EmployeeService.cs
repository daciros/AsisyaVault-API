using System.Diagnostics;
using System.Globalization;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public interface IEmployeeService
{
    Task<PagedResultDto<EmployeeResponseDto>> GetPagedAsync(EmployeeFilterDto filter, CancellationToken ct);
    Task<EmployeeResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<EmployeeResponseDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct);
    Task<BulkImportResponseDto> BulkCreateAsync(IReadOnlyList<CreateEmployeeDto> items, CancellationToken ct);
    Task<BulkImportResponseDto> BulkImportCsvAsync(Stream csvStream, CancellationToken ct);
    string GetCsvTemplate();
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

    public async Task<BulkImportResponseDto> BulkCreateAsync(IReadOnlyList<CreateEmployeeDto> items, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var now = DateTime.UtcNow;
        var errors = new List<string>();
        var validEntities = new List<Employee>(items.Count);

        for (var i = 0; i < items.Count; i++)
        {
            var dto = items[i];
            if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
            {
                errors.Add($"Registro #{i + 1}: FirstName y LastName son obligatorios.");
                continue;
            }

            validEntities.Add(new Employee
            {
                EmployeeId = Guid.NewGuid().ToString(),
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
                Notes = dto.Notes?.Trim(),
                ReportsTo = dto.ReportsTo?.Trim(),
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
        var dtos = rows.Select(r => new CreateEmployeeDto(
            LastName: CsvHelperUtil.GetOptional(r, "LastName", "Apellido") ?? string.Empty,
            FirstName: CsvHelperUtil.GetOptional(r, "FirstName", "Nombre") ?? string.Empty,
            Title: CsvHelperUtil.GetOptional(r, "Title", "Cargo"),
            TitleOfCourtesy: CsvHelperUtil.GetOptional(r, "TitleOfCourtesy", "Tratamiento"),
            BirthDate: ParseOptionalDate(CsvHelperUtil.GetOptional(r, "BirthDate", "FechaNacimiento")),
            HireDate: ParseOptionalDate(CsvHelperUtil.GetOptional(r, "HireDate", "FechaIngreso")),
            Address: CsvHelperUtil.GetOptional(r, "Address", "Direccion"),
            City: CsvHelperUtil.GetOptional(r, "City", "Ciudad"),
            Region: CsvHelperUtil.GetOptional(r, "Region"),
            PostalCode: CsvHelperUtil.GetOptional(r, "PostalCode", "CodigoPostal"),
            Country: CsvHelperUtil.GetOptional(r, "Country", "Pais"),
            HomePhone: CsvHelperUtil.GetOptional(r, "HomePhone", "Telefono"),
            Extension: CsvHelperUtil.GetOptional(r, "Extension"),
            PhotoBase64: null,
            Notes: CsvHelperUtil.GetOptional(r, "Notes", "Notas"),
            ReportsTo: CsvHelperUtil.GetOptional(r, "ReportsTo")
        )).ToList();

        return await BulkCreateAsync(dtos, ct);
    }

    public string GetCsvTemplate() =>
        string.Join("\n",
            "FirstName,LastName,Title,TitleOfCourtesy,BirthDate,HireDate,Address,City,Region,PostalCode,Country,HomePhone,Extension,Notes",
            "Sofía,Ramírez,Arquitecta Cloud,Ing.,1992-05-14,2023-02-01,Calle 85 #12-30,Bogotá,Cundinamarca,110221,Colombia,+57 300 5550505,101,Especialista en infraestructura AWS y Azure",
            "Mateo,Vargas,Ingeniero DevOps,Ing.,1990-11-22,2022-08-15,Cra 43A #1-50,Medellín,Antioquia,050021,Colombia,+57 310 5550606,102,Automatización CI/CD y Kubernetes"
        ) + "\n";

    private static DateTime? ParseOptionalDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt)
            ? dt
            : null;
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
