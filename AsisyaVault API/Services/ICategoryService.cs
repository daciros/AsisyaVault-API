using AsisyaVault_API.DTOs;

namespace AsisyaVault_API.Services;

public interface ICategoryService
{
    Task<PagedResultDto<CategoryResponseDto>> GetPagedAsync(CategoryFilterDto filter, CancellationToken ct);
    Task<CategoryResponseDto?> GetByIdAsync(string id, CancellationToken ct);
    Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto, CancellationToken ct);
    Task<CategoryResponseDto?> UpdateAsync(string id, UpdateCategoryDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}
