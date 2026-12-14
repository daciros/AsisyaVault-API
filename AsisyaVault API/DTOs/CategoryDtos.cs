namespace AsisyaVault_API.DTOs;

public record CreateCategoryDto(
    string CategoryName,
    string? Description,
    string? PictureBase64
);

public record UpdateCategoryDto(
    string CategoryName,
    string? Description,
    string? PictureBase64
);

public record CategoryResponseDto(
    string CategoryId,
    string CategoryName,
    string? Description,
    string? PictureBase64
);

public class CategoryFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public bool? HasPicture { get; set; }
    public string? SortBy { get; set; }
    public string? SortDir { get; set; }
}
