namespace AsisyaVault_API.DTOs;

public record CreateShipperDto(
    string CompanyName,
    string? Phone
);

public record UpdateShipperDto(
    string CompanyName,
    string? Phone
);

public record ShipperResponseDto(
    string ShipperId,
    string CompanyName,
    string? Phone
);

public class ShipperFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? Phone { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
