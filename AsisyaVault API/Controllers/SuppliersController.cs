using System.Text;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class SuppliersController : ControllerBase
{
    private readonly ISupplierService _service;
    private readonly IValidator<CreateSupplierDto> _createValidator;
    private readonly IValidator<UpdateSupplierDto> _updateValidator;

    public SuppliersController(
        ISupplierService service,
        IValidator<CreateSupplierDto> createValidator,
        IValidator<UpdateSupplierDto> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet("/Suppliers")]
    public async Task<ActionResult<PagedResultDto<SupplierResponseDto>>> GetPaged(
        [FromQuery] SupplierFilterDto filter,
        CancellationToken ct) => Ok(await _service.GetPagedAsync(filter, ct));

    [HttpGet("/Suppliers/{id}")]
    public async Task<ActionResult<SupplierResponseDto>> GetById(string id, CancellationToken ct)
    {
        var item = await _service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("/Suppliers")]
    public async Task<ActionResult<SupplierResponseDto>> Create(
        [FromBody] CreateSupplierDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var created = await _service.CreateAsync(dto, ct);
        return Created($"/Suppliers/{created.SupplierId}", created);
    }

    [HttpPost("/Suppliers/bulk")]
    public async Task<ActionResult<BulkImportResponseDto>> BulkCreate(
        [FromBody] IReadOnlyList<CreateSupplierDto> items,
        CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest(new { message = "Debe enviar al menos un proveedor." });

        var result = await _service.BulkCreateAsync(items, ct);
        return Ok(result);
    }

    [HttpPost("/Suppliers/bulk/csv")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BulkImportResponseDto>> BulkImportCsv(
        IFormFile file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Debe seleccionar un archivo CSV válido." });

        await using var stream = file.OpenReadStream();
        var result = await _service.BulkImportCsvAsync(stream, ct);
        return Ok(result);
    }

    [HttpGet("/Suppliers/bulk/template")]
    public IActionResult DownloadCsvTemplate()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(_service.GetCsvTemplate())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "suppliers_template.csv");
    }

    [HttpPut("/Suppliers/{id}")]
    public async Task<ActionResult<SupplierResponseDto>> Update(
        string id,
        [FromBody] UpdateSupplierDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var updated = await _service.UpdateAsync(id, dto, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("/Suppliers/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
