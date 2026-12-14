using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public interface IOrderService
{
    Task<PagedResultDto<OrderResponseDto>> GetPagedOrdersAsync(OrderFilterDto filter, CancellationToken ct);
    Task<OrderResponseDto?> GetOrderByIdAsync(string id, CancellationToken ct);
    Task<OrderResponseDto> CreateOrderAsync(CreateOrderDto dto, CancellationToken ct);
    Task<OrderResponseDto?> UpdateOrderAsync(string id, UpdateOrderDto dto, CancellationToken ct);
    Task<bool> DeleteOrderAsync(string id, CancellationToken ct);

    Task<PagedResultDto<OrderDetailResponseDto>> GetPagedDetailsAsync(OrderDetailFilterDto filter, CancellationToken ct);
    Task<OrderDetailResponseDto> UpsertDetailAsync(string orderId, OrderDetailItemDto item, CancellationToken ct);
    Task<bool> DeleteDetailAsync(string orderId, string productId, CancellationToken ct);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repo;

    public OrderService(IOrderRepository repo) => _repo = repo;

    public async Task<PagedResultDto<OrderResponseDto>> GetPagedOrdersAsync(OrderFilterDto filter, CancellationToken ct)
    {
        var (items, total) = await _repo.GetPagedOrdersAsync(filter, ct);
        return new PagedResultDto<OrderResponseDto>(
            items.Select(MapOrder).ToList(),
            total,
            Math.Max(1, filter.Page),
            Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<OrderResponseDto?> GetOrderByIdAsync(string id, CancellationToken ct)
    {
        var order = await _repo.GetOrderByIdWithDetailsAsync(id, ct);
        return order is null ? null : MapOrder(order);
    }

    public async Task<OrderResponseDto> CreateOrderAsync(CreateOrderDto dto, CancellationToken ct)
    {
        var order = new Order
        {
            CustomerId = dto.CustomerId,
            EmployeeId = dto.EmployeeId,
            OrderDate = dto.OrderDate ?? DateTime.UtcNow,
            RequiredDate = dto.RequiredDate,
            ShippedDate = dto.ShippedDate,
            ShipVia = dto.ShipVia,
            Freight = dto.Freight,
            ShipName = dto.ShipName?.Trim(),
            ShipAddress = dto.ShipAddress?.Trim(),
            ShipCity = dto.ShipCity?.Trim(),
            ShipRegion = dto.ShipRegion?.Trim(),
            ShipPostalCode = dto.ShipPostalCode?.Trim(),
            ShipCountry = dto.ShipCountry?.Trim(),
            EncryptionKeyId = "layer4:default"
        };

        if (dto.Details is not null)
        {
            foreach (var item in dto.Details)
            {
                order.OrderDetails.Add(new OrderDetail
                {
                    OrderId = order.OrderId,
                    ProductId = item.ProductId,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    Discount = item.Discount,
                    EncryptionKeyId = "layer4:default"
                });
            }
        }

        await _repo.AddOrderAsync(order, ct);
        var loaded = await _repo.GetOrderByIdWithDetailsAsync(order.OrderId, ct);
        return MapOrder(loaded ?? order);
    }

    public async Task<OrderResponseDto?> UpdateOrderAsync(string id, UpdateOrderDto dto, CancellationToken ct)
    {
        var order = await _repo.GetOrderByIdTrackedAsync(id, ct);
        if (order is null) return null;

        order.CustomerId = dto.CustomerId;
        order.EmployeeId = dto.EmployeeId;
        order.OrderDate = dto.OrderDate;
        order.RequiredDate = dto.RequiredDate;
        order.ShippedDate = dto.ShippedDate;
        order.ShipVia = dto.ShipVia;
        order.Freight = dto.Freight;
        order.ShipName = dto.ShipName?.Trim();
        order.ShipAddress = dto.ShipAddress?.Trim();
        order.ShipCity = dto.ShipCity?.Trim();
        order.ShipRegion = dto.ShipRegion?.Trim();
        order.ShipPostalCode = dto.ShipPostalCode?.Trim();
        order.ShipCountry = dto.ShipCountry?.Trim();

        if (dto.Details is not null)
        {
            order.OrderDetails.Clear();
            foreach (var item in dto.Details)
            {
                order.OrderDetails.Add(new OrderDetail
                {
                    OrderId = order.OrderId,
                    ProductId = item.ProductId,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    Discount = item.Discount,
                    EncryptionKeyId = "layer4:default"
                });
            }
        }

        await _repo.UpdateOrderAsync(order, ct);
        var loaded = await _repo.GetOrderByIdWithDetailsAsync(order.OrderId, ct);
        return MapOrder(loaded ?? order);
    }

    public async Task<bool> DeleteOrderAsync(string id, CancellationToken ct)
    {
        var order = await _repo.GetOrderByIdTrackedAsync(id, ct);
        if (order is null) return false;
        await _repo.DeleteOrderAsync(order, ct);
        return true;
    }

    public async Task<PagedResultDto<OrderDetailResponseDto>> GetPagedDetailsAsync(
        OrderDetailFilterDto filter,
        CancellationToken ct)
    {
        var (items, total) = await _repo.GetPagedDetailsAsync(filter, ct);
        return new PagedResultDto<OrderDetailResponseDto>(
            items.Select(MapDetail).ToList(),
            total,
            Math.Max(1, filter.Page),
            Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<OrderDetailResponseDto> UpsertDetailAsync(
        string orderId,
        OrderDetailItemDto item,
        CancellationToken ct)
    {
        var existing = await _repo.GetDetailTrackedAsync(orderId, item.ProductId, ct);
        if (existing is null)
        {
            var created = new OrderDetail
            {
                OrderId = orderId,
                ProductId = item.ProductId,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                Discount = item.Discount,
                EncryptionKeyId = "layer4:default"
            };
            await _repo.AddDetailAsync(created, ct);
            return MapDetail(created);
        }

        existing.UnitPrice = item.UnitPrice;
        existing.Quantity = item.Quantity;
        existing.Discount = item.Discount;
        await _repo.UpdateDetailAsync(existing, ct);
        return MapDetail(existing);
    }

    public async Task<bool> DeleteDetailAsync(string orderId, string productId, CancellationToken ct)
    {
        var existing = await _repo.GetDetailTrackedAsync(orderId, productId, ct);
        if (existing is null) return false;
        await _repo.DeleteDetailAsync(existing, ct);
        return true;
    }

    private static OrderDetailResponseDto MapDetail(OrderDetail od)
    {
        var lineTotal = Math.Round(od.UnitPrice * od.Quantity * (decimal)(1f - od.Discount), 2);
        return new OrderDetailResponseDto(
            od.OrderId,
            od.ProductId,
            od.Product?.ProductName,
            od.UnitPrice,
            od.Quantity,
            od.Discount,
            lineTotal);
    }

    private static OrderResponseDto MapOrder(Order o)
    {
        var details = o.OrderDetails.Select(MapDetail).ToList();
        var totalAmount = details.Sum(d => d.LineTotal) + (o.Freight ?? 0m);
        var employeeName = o.Employee is not null ? $"{o.Employee.FirstName} {o.Employee.LastName}".Trim() : null;

        return new OrderResponseDto(
            o.OrderId,
            o.CustomerId,
            o.Customer?.CompanyName,
            o.EmployeeId,
            employeeName,
            o.OrderDate,
            o.RequiredDate,
            o.ShippedDate,
            o.ShipVia,
            o.Shipper?.CompanyName,
            o.Freight,
            o.ShipName,
            o.ShipAddress,
            o.ShipCity,
            o.ShipRegion,
            o.ShipPostalCode,
            o.ShipCountry,
            totalAmount,
            details);
    }
}
