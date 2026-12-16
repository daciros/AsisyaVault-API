using System.Text;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _service;
    private readonly IValidator<CreateCustomerDto> _createValidator;
    private readonly IValidator<UpdateCustomerDto> _updateValidator;

    public CustomersController(
        ICustomerService service,
        IValidator<CreateCustomerDto> createValidator,
        IValidator<UpdateCustomerDto> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet("/Customers")]
    public async Task<ActionResult<PagedResultDto<CustomerResponseDto>>> GetPaged(
        [FromQuery] CustomerFilterDto filter,
        CancellationToken ct) => Ok(await _service.GetPagedAsync(filter, ct));

    [HttpGet("/Customers/{id}")]
    public async Task<ActionResult<CustomerResponseDto>> GetById(string id, CancellationToken ct)
    {
        var item = await _service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("/Customers")]
    public async Task<ActionResult<CustomerResponseDto>> Create(
        [FromBody] CreateCustomerDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var created = await _service.CreateAsync(dto, ct);
        return Created($"/Customers/{created.CustomerId}", created);
    }

    [HttpPost("/Customers/bulk")]
    public async Task<ActionResult<BulkImportResponseDto>> BulkCreate(
        [FromBody] IReadOnlyList<CreateCustomerDto> items,
        CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest(new { message = "Debe enviar al menos un cliente." });

        var result = await _service.BulkCreateAsync(items, ct);
        return Ok(result);
    }

    [HttpPost("/Customers/bulk/csv")]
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

    [HttpGet("/Customers/bulk/template")]
    public IActionResult DownloadCsvTemplate()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(_service.GetCsvTemplate())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "customers_template.csv");
    }

    [HttpPut("/Customers/{id}")]
    public async Task<ActionResult<CustomerResponseDto>> Update(
        string id,
        [FromBody] UpdateCustomerDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var updated = await _service.UpdateAsync(id, dto, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("/Customers/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
