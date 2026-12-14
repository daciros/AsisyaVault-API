using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class ShippersController : ControllerBase
{
    private readonly IShipperService _service;
    private readonly IValidator<CreateShipperDto> _createValidator;
    private readonly IValidator<UpdateShipperDto> _updateValidator;

    public ShippersController(
        IShipperService service,
        IValidator<CreateShipperDto> createValidator,
        IValidator<UpdateShipperDto> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet("/Shippers")]
    public async Task<ActionResult<PagedResultDto<ShipperResponseDto>>> GetPaged(
        [FromQuery] ShipperFilterDto filter,
        CancellationToken ct) => Ok(await _service.GetPagedAsync(filter, ct));

    [HttpGet("/Shippers/{id}")]
    public async Task<ActionResult<ShipperResponseDto>> GetById(string id, CancellationToken ct)
    {
        var item = await _service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("/Shippers")]
    public async Task<ActionResult<ShipperResponseDto>> Create(
        [FromBody] CreateShipperDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var created = await _service.CreateAsync(dto, ct);
        return Created($"/Shippers/{created.ShipperId}", created);
    }

    [HttpPut("/Shippers/{id}")]
    public async Task<ActionResult<ShipperResponseDto>> Update(
        string id,
        [FromBody] UpdateShipperDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var updated = await _service.UpdateAsync(id, dto, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("/Shippers/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
