using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IValidator<CreateProductDto> _createValidator;
    private readonly IValidator<UpdateProductDto> _updateValidator;
    private readonly IValidator<BulkProductRequestDto> _bulkValidator;

    public ProductsController(
        IProductService productService,
        IValidator<CreateProductDto> createValidator,
        IValidator<UpdateProductDto> updateValidator,
        IValidator<BulkProductRequestDto> bulkValidator)
    {
        _productService = productService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _bulkValidator = bulkValidator;
    }

    [HttpGet("/Products")]
    public async Task<ActionResult<PagedResultDto<ProductResponseDto>>> GetProducts(
        [FromQuery] ProductFilterDto filter,
        CancellationToken ct = default)
    {
        var result = await _productService.GetPagedAsync(filter, ct);
        return Ok(result);
    }

    [HttpGet("/Products/{id}")]
    public async Task<ActionResult<ProductResponseDto>> GetById(string id, CancellationToken ct)
    {
        var product = await _productService.GetByIdAsync(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost("/Product")]
    public async Task<ActionResult<ProductResponseDto>> Create(
        [FromBody] CreateProductDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        try
        {
            var created = await _productService.CreateAsync(dto, ct);
            return Created($"/Products/{created.ProductId}", created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("/Product/bulk")]
    public async Task<ActionResult<BulkProductResponseDto>> BulkCreate(
        [FromBody] BulkProductRequestDto dto,
        CancellationToken ct)
    {
        var validation = await _bulkValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        try
        {
            var result = await _productService.BulkCreateAsync(dto, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("/Products/{id}")]
    public async Task<ActionResult<ProductResponseDto>> Update(
        string id,
        [FromBody] UpdateProductDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        try
        {
            var updated = await _productService.UpdateAsync(id, dto, ct);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("/Products/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var deleted = await _productService.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }
}
