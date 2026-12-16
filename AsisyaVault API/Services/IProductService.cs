using AsisyaVault_API.DTOs;

namespace AsisyaVault_API.Services;

public interface IProductService
{
    Task<ProductResponseDto> CreateAsync(CreateProductDto dto, CancellationToken ct);
    Task<BulkProductResponseDto> BulkCreateAsync(BulkProductRequestDto dto, CancellationToken ct);
    Task<BulkImportResponseDto> BulkImportCsvAsync(Stream csvStream, string? defaultCategoryId, CancellationToken ct);
    string GetCsvTemplate();
    Task<PagedResultDto<ProductResponseDto>> GetPagedAsync(ProductFilterDto filter, CancellationToken ct);
    Task<ProductResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<ProductResponseDto?> UpdateAsync(string id, UpdateProductDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}
