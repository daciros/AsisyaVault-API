namespace AsisyaVault_API.DTOs;

public record CreateEmployeeDto(
    string LastName,
    string FirstName,
    string? Title,
    string? TitleOfCourtesy,
    DateTime? BirthDate,
    DateTime? HireDate,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? HomePhone,
    string? Extension,
    string? PhotoBase64,
    string? Notes,
    string? ReportsTo
);

public record UpdateEmployeeDto(
    string LastName,
    string FirstName,
    string? Title,
    string? TitleOfCourtesy,
    DateTime? BirthDate,
    DateTime? HireDate,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? HomePhone,
    string? Extension,
    string? PhotoBase64,
    string? Notes,
    string? ReportsTo
);

public record EmployeeResponseDto(
    string EmployeeId,
    string LastName,
    string FirstName,
    string? Title,
    string? TitleOfCourtesy,
    DateTime? BirthDate,
    DateTime? HireDate,
    string? City,
    string? Country,
    string? HomePhone,
    string? ReportsTo,
    string? PhotoBase64
);

public class EmployeeFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public string? Title { get; set; }
    public string? ReportsTo { get; set; }
    public DateTime? HireDateFrom { get; set; }
    public DateTime? HireDateTo { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
