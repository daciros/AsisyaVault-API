namespace AsisyaVault_API.DTOs;

public record CreateProductDto(
    string ProductName,
    string CategoryId,
    decimal UnitPrice,
    short UnitsInStock,
    bool Discontinued,
    string? QuantityPerUnit = null,
    string? SupplierId = null
);

public record UpdateProductDto(
    string ProductName,
    string CategoryId,
    decimal UnitPrice,
    short UnitsInStock,
    bool Discontinued,
    string? QuantityPerUnit = null,
    string? SupplierId = null
);

public record BulkProductRequestDto(
    int Count,
    string CategoryId
);

public record BulkProductResponseDto(
    int InsertedCount,
    string CategoryId,
    long ElapsedMilliseconds
);

public record ProductResponseDto(
    string ProductId,
    string ProductName,
    string? CategoryId,
    string? CategoryName,
    string? CategoryPictureBase64,
    decimal UnitPrice,
    short UnitsInStock,
    bool Discontinued
);

public class ProductFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string? SupplierId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? Discontinued { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}

public record PagedResultDto<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int Size
);
