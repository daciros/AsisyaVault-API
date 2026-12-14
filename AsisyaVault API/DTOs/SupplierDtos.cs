namespace AsisyaVault_API.DTOs;

public record CreateSupplierDto(
    string CompanyName,
    string? ContactName,
    string? ContactTitle,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? Phone,
    string? Fax,
    string? HomePage
);

public record UpdateSupplierDto(
    string CompanyName,
    string? ContactName,
    string? ContactTitle,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? Phone,
    string? Fax,
    string? HomePage
);

public record SupplierResponseDto(
    string SupplierId,
    string CompanyName,
    string? ContactName,
    string? ContactTitle,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? Phone,
    string? Fax,
    string? HomePage
);

public class SupplierFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public string? ContactTitle { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
