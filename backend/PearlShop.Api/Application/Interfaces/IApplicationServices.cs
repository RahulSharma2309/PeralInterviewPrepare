using PearlShop.Api.Application.DTOs;

namespace PearlShop.Api.Application.Interfaces;

/// <summary>
/// STRATEGY PATTERN (POLYMORPHISM): Multiple pricing strategies can be swapped at runtime.
/// Interview: "Open/Closed Principle — add BlackFridayPricingStrategy without changing OrderService."
/// </summary>
public interface IPricingStrategy
{
    decimal CalculateLineTotal(decimal unitPrice, int quantity);
    string StrategyName { get; }
}

public interface IOrderService
{
    Task<OrderResultDto> PlaceOrderAsync(int userId, CreateOrderDto dto, CancellationToken ct = default);
    Task<IReadOnlyList<OrderSummaryDto>> GetUserOrdersAsync(int userId, CancellationToken ct = default);
}

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(ProductQuery query, CancellationToken ct = default);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken ct = default);
}

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default);
    Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken ct = default);
}

public interface ITokenService
{
    string GenerateToken(int userId, string email, string role);
}
