using PearlShop.Api.Application.Interfaces;

namespace PearlShop.Api.Application.Services.Pricing;

/// <summary>
/// CONCRETE STRATEGY: Standard pricing — no discount.
/// Registered in DI as default IPricingStrategy implementation.
/// </summary>
public class StandardPricingStrategy : IPricingStrategy
{
    public string StrategyName => "Standard";

    public decimal CalculateLineTotal(decimal unitPrice, int quantity) =>
        unitPrice * quantity;
}

/// <summary>
/// CONCRETE STRATEGY: Bulk discount — 10% off when quantity >= 5.
/// POLYMORPHISM: Same interface, different algorithm at runtime.
/// </summary>
public class BulkDiscountPricingStrategy : IPricingStrategy
{
    public string StrategyName => "BulkDiscount";

    public decimal CalculateLineTotal(decimal unitPrice, int quantity)
    {
        var total = unitPrice * quantity;
        return quantity >= 5 ? total * 0.90m : total;
    }
}
