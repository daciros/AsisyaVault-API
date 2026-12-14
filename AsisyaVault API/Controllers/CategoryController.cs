using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class CategoryController : ControllerBase
{
    private readonly ICategoryService _categoryService;
    private readonly IValidator<CreateCategoryDto> _createValidator;
    private readonly IValidator<UpdateCategoryDto> _updateValidator;

    public CategoryController(
        ICategoryService categoryService,
        IValidator<CreateCategoryDto> createValidator,
        IValidator<UpdateCategoryDto> updateValidator)
    {
        _categoryService = categoryService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet("/Category")]
    public async Task<ActionResult<PagedResultDto<CategoryResponseDto>>> GetPaged(
        [FromQuery] CategoryFilterDto filter,
        CancellationToken ct)
    {
        var result = await _categoryService.GetPagedAsync(filter, ct);
        return Ok(result);
    }

    [HttpGet("/Category/{id}")]
    public async Task<ActionResult<CategoryResponseDto>> GetById(string id, CancellationToken ct)
    {
        var category = await _categoryService.GetByIdAsync(id, ct);
        return category is null ? NotFound() : Ok(category);
    }

    [HttpPost("/Category")]
    public async Task<ActionResult<CategoryResponseDto>> Create(
        [FromBody] CreateCategoryDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var created = await _categoryService.CreateAsync(dto, ct);
        return Created($"/Category/{created.CategoryId}", created);
    }

    [HttpPut("/Category/{id}")]
    public async Task<ActionResult<CategoryResponseDto>> Update(
        string id,
        [FromBody] UpdateCategoryDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var updated = await _categoryService.UpdateAsync(id, dto, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("/Category/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var deleted = await _categoryService.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }
}
