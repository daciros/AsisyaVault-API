using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<PagedResultDto<CategoryResponseDto>> GetPagedAsync(CategoryFilterDto filter, CancellationToken ct)
    {
        var (items, totalCount) = await _categoryRepository.GetPagedAsync(filter, ct);
        return new PagedResultDto<CategoryResponseDto>(
            items.Select(MapToDto).ToList(),
            totalCount,
            Math.Max(1, filter.Page),
            Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var category = await _categoryRepository.GetByIdAsync(id, ct);
        return category is null ? null : MapToDto(category);
    }

    public async Task<CategoryResponseDto> CreateAsync(CreateCategoryDto dto, CancellationToken ct)
    {
        var category = new Category
        {
            CategoryName = dto.CategoryName.Trim(),
            Description = dto.Description?.Trim(),
            Picture = DecodeBase64(dto.PictureBase64),
            EncryptionKeyId = "layer4:default"
        };

        await _categoryRepository.AddAsync(category, ct);
        return MapToDto(category);
    }

    public async Task<CategoryResponseDto?> UpdateAsync(string id, UpdateCategoryDto dto, CancellationToken ct)
    {
        var category = await _categoryRepository.GetByIdTrackedAsync(id, ct);
        if (category is null) return null;

        category.CategoryName = dto.CategoryName.Trim();
        category.Description = dto.Description?.Trim();
        if (dto.PictureBase64 is not null)
            category.Picture = DecodeBase64(dto.PictureBase64);

        await _categoryRepository.UpdateAsync(category, ct);
        return MapToDto(category);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct)
    {
        var category = await _categoryRepository.GetByIdTrackedAsync(id, ct);
        if (category is null) return false;

        await _categoryRepository.DeleteAsync(category, ct);
        return true;
    }

    private static byte[]? DecodeBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var clean = value.Contains(',') ? value[(value.IndexOf(',') + 1)..] : value;
        return Convert.FromBase64String(clean);
    }

    private static CategoryResponseDto MapToDto(Category category) =>
        new(
            category.CategoryId,
            category.CategoryName,
            category.Description,
            category.Picture is not null ? Convert.ToBase64String(category.Picture) : null
        );
}
