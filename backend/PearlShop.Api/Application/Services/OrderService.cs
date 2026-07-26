using Microsoft.EntityFrameworkCore;
using PearlShop.Api.Application.DTOs;
using PearlShop.Api.Application.Interfaces;
using PearlShop.Api.Domain.Entities;
using PearlShop.Api.Domain.Interfaces;

namespace PearlShop.Api.Application.Services;

/// <summary>
/// SINGLE RESPONSIBILITY: Orchestrates order placement — doesn't know about HTTP or SQL.
/// ASYNC/AWAIT: All I/O is async — never block thread pool with .Result or .Wait().
///
/// Interview talking points:
/// - Transaction boundary via UnitOfWork.SaveChangesAsync
/// - Idempotency consideration: production would add idempotency key on POST /orders
/// - Retry semantics: transient DB errors handled at infrastructure layer
/// </summary>
public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPricingStrategy _pricingStrategy;

    public OrderService(IUnitOfWork unitOfWork, IPricingStrategy pricingStrategy)
    {
        _unitOfWork = unitOfWork;
        _pricingStrategy = pricingStrategy;
    }

    public async Task<OrderResultDto> PlaceOrderAsync(int userId, CreateOrderDto dto, CancellationToken ct = default)
    {
        // ASYNC: Sequential awaits — each DB call releases thread back to pool
        var order = new Order
        {
            UserId = userId,
            ShippingAddress = dto.ShippingAddress,
            Items = new List<OrderItem>()
        };

        foreach (var line in dto.Items)
        {
            var product = await _unitOfWork.Products.GetByIdAsync(line.ProductId, ct)
                ?? throw new KeyNotFoundException($"Product {line.ProductId} not found");

            if (!product.CanFulfill(line.Quantity))
                throw new InvalidOperationException($"Product '{product.Name}' has insufficient stock");

            var lineTotal = _pricingStrategy.CalculateLineTotal(product.Price, line.Quantity);

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                UnitPrice = product.Price
            });

            product.ReduceStock(line.Quantity);
            await _unitOfWork.Products.UpdateAsync(product, ct);
        }

        order.RecalculateTotal();
        order.MarkConfirmed();

        await _unitOfWork.Orders.AddAsync(order, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new OrderResultDto(order.Id, order.TotalAmount, order.Status, order.CreatedAt);
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetUserOrdersAsync(int userId, CancellationToken ct = default)
    {
        var orders = await _unitOfWork.Orders.GetByUserIdAsync(userId, ct);

        return orders.Select(o => new OrderSummaryDto(
            o.Id,
            o.TotalAmount,
            o.Status,
            o.CreatedAt,
            o.Items.Count
        )).ToList();
    }
}
