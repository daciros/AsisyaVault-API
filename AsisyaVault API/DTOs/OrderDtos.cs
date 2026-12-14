namespace AsisyaVault_API.DTOs;

public record OrderDetailItemDto(
    string ProductId,
    decimal UnitPrice,
    short Quantity,
    float Discount
);

public record CreateOrderDto(
    string? CustomerId,
    string? EmployeeId,
    DateTime? OrderDate,
    DateTime? RequiredDate,
    DateTime? ShippedDate,
    string? ShipVia,
    decimal? Freight,
    string? ShipName,
    string? ShipAddress,
    string? ShipCity,
    string? ShipRegion,
    string? ShipPostalCode,
    string? ShipCountry,
    List<OrderDetailItemDto>? Details
);

public record UpdateOrderDto(
    string? CustomerId,
    string? EmployeeId,
    DateTime? OrderDate,
    DateTime? RequiredDate,
    DateTime? ShippedDate,
    string? ShipVia,
    decimal? Freight,
    string? ShipName,
    string? ShipAddress,
    string? ShipCity,
    string? ShipRegion,
    string? ShipPostalCode,
    string? ShipCountry,
    List<OrderDetailItemDto>? Details
);

public record OrderDetailResponseDto(
    string OrderId,
    string ProductId,
    string? ProductName,
    decimal UnitPrice,
    short Quantity,
    float Discount,
    decimal LineTotal
);

public record OrderResponseDto(
    string OrderId,
    string? CustomerId,
    string? CustomerCompanyName,
    string? EmployeeId,
    string? EmployeeFullName,
    DateTime? OrderDate,
    DateTime? RequiredDate,
    DateTime? ShippedDate,
    string? ShipVia,
    string? ShipperCompanyName,
    decimal? Freight,
    string? ShipName,
    string? ShipAddress,
    string? ShipCity,
    string? ShipRegion,
    string? ShipPostalCode,
    string? ShipCountry,
    decimal TotalAmount,
    IReadOnlyList<OrderDetailResponseDto> Details
);

public class OrderFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? CustomerId { get; set; }
    public string? EmployeeId { get; set; }
    public string? ShipVia { get; set; }
    public string? ShipCountry { get; set; }
    public string? ShipCity { get; set; }
    public DateTime? OrderDateFrom { get; set; }
    public DateTime? OrderDateTo { get; set; }
    public decimal? MinFreight { get; set; }
    public decimal? MaxFreight { get; set; }
    public bool? Shipped { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}

public class OrderDetailFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? OrderId { get; set; }
    public string? ProductId { get; set; }
    public string? ProductSearch { get; set; }
    public decimal? MinUnitPrice { get; set; }
    public decimal? MaxUnitPrice { get; set; }
    public short? MinQuantity { get; set; }
    public short? MaxQuantity { get; set; }
    public bool? HasDiscount { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
