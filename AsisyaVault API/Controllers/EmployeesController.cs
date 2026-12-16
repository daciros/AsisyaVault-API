using System.Text;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _service;
    private readonly IValidator<CreateEmployeeDto> _createValidator;
    private readonly IValidator<UpdateEmployeeDto> _updateValidator;

    public EmployeesController(
        IEmployeeService service,
        IValidator<CreateEmployeeDto> createValidator,
        IValidator<UpdateEmployeeDto> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet("/Employees")]
    public async Task<ActionResult<PagedResultDto<EmployeeResponseDto>>> GetPaged(
        [FromQuery] EmployeeFilterDto filter,
        CancellationToken ct) => Ok(await _service.GetPagedAsync(filter, ct));

    [HttpGet("/Employees/{id}")]
    public async Task<ActionResult<EmployeeResponseDto>> GetById(string id, CancellationToken ct)
    {
        var item = await _service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("/Employees")]
    public async Task<ActionResult<EmployeeResponseDto>> Create(
        [FromBody] CreateEmployeeDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var created = await _service.CreateAsync(dto, ct);
        return Created($"/Employees/{created.EmployeeId}", created);
    }

    [HttpPost("/Employees/bulk")]
    public async Task<ActionResult<BulkImportResponseDto>> BulkCreate(
        [FromBody] IReadOnlyList<CreateEmployeeDto> items,
        CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest(new { message = "Debe enviar al menos un empleado." });

        var result = await _service.BulkCreateAsync(items, ct);
        return Ok(result);
    }

    [HttpPost("/Employees/bulk/csv")]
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

    [HttpGet("/Employees/bulk/template")]
    public IActionResult DownloadCsvTemplate()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(_service.GetCsvTemplate())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "employees_template.csv");
    }

    [HttpPut("/Employees/{id}")]
    public async Task<ActionResult<EmployeeResponseDto>> Update(
        string id,
        [FromBody] UpdateEmployeeDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var updated = await _service.UpdateAsync(id, dto, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("/Employees/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
