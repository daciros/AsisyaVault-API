using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _service;
    private readonly IValidator<CreateOrderDto> _createValidator;
    private readonly IValidator<UpdateOrderDto> _updateValidator;
    private readonly IValidator<OrderDetailItemDto> _detailValidator;

    public OrdersController(
        IOrderService service,
        IValidator<CreateOrderDto> createValidator,
        IValidator<UpdateOrderDto> updateValidator,
        IValidator<OrderDetailItemDto> detailValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _detailValidator = detailValidator;
    }

    // --- ORDERS ---

    [HttpGet("/Orders")]
    public async Task<ActionResult<PagedResultDto<OrderResponseDto>>> GetOrders(
        [FromQuery] OrderFilterDto filter,
        CancellationToken ct) => Ok(await _service.GetPagedOrdersAsync(filter, ct));

    [HttpGet("/Orders/{id}")]
    public async Task<ActionResult<OrderResponseDto>> GetOrderById(string id, CancellationToken ct)
    {
        var order = await _service.GetOrderByIdAsync(id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("/Orders")]
    public async Task<ActionResult<OrderResponseDto>> CreateOrder(
        [FromBody] CreateOrderDto dto,
        CancellationToken ct)
    {
        var validation = await _createValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var created = await _service.CreateOrderAsync(dto, ct);
        return Created($"/Orders/{created.OrderId}", created);
    }

    [HttpPut("/Orders/{id}")]
    public async Task<ActionResult<OrderResponseDto>> UpdateOrder(
        string id,
        [FromBody] UpdateOrderDto dto,
        CancellationToken ct)
    {
        var validation = await _updateValidator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var updated = await _service.UpdateOrderAsync(id, dto, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("/Orders/{id}")]
    public async Task<IActionResult> DeleteOrder(string id, CancellationToken ct) =>
        await _service.DeleteOrderAsync(id, ct) ? NoContent() : NotFound();

    // --- ORDER DETAILS ---

    [HttpGet("/OrderDetails")]
    public async Task<ActionResult<PagedResultDto<OrderDetailResponseDto>>> GetOrderDetails(
        [FromQuery] OrderDetailFilterDto filter,
        CancellationToken ct) => Ok(await _service.GetPagedDetailsAsync(filter, ct));

    [HttpPut("/Orders/{orderId}/details")]
    public async Task<ActionResult<OrderDetailResponseDto>> UpsertOrderDetail(
        string orderId,
        [FromBody] OrderDetailItemDto item,
        CancellationToken ct)
    {
        var validation = await _detailValidator.ValidateAsync(item, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var result = await _service.UpsertDetailAsync(orderId, item, ct);
        return Ok(result);
    }

    [HttpDelete("/Orders/{orderId}/details/{productId}")]
    public async Task<IActionResult> DeleteOrderDetail(
        string orderId,
        string productId,
        CancellationToken ct) =>
        await _service.DeleteDetailAsync(orderId, productId, ct) ? NoContent() : NotFound();
}
