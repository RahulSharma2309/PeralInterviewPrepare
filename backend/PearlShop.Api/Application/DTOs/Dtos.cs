namespace PearlShop.Api.Application.DTOs;

public record ProductQuery(string? Search, int? CategoryId, int Page = 1, int PageSize = 20);

public record ProductDto(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    string CategoryName,
    bool IsActive
);

public record CreateOrderDto(string ShippingAddress, List<OrderLineDto> Items);
public record OrderLineDto(int ProductId, int Quantity);

public record OrderResultDto(int OrderId, decimal TotalAmount, string Status, DateTime CreatedAt);
public record OrderSummaryDto(int Id, decimal TotalAmount, string Status, DateTime CreatedAt, int ItemCount);

public record RegisterDto(string Email, string Password, string FullName);
public record LoginDto(string Email, string Password);
public record AuthResponseDto(string Token, string Email, string FullName, string Role);

public record ApiErrorResponse(string Message, string? TraceId = null, Dictionary<string, string[]>? Errors = null);
