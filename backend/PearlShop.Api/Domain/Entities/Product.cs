namespace PearlShop.Api.Domain.Entities;

/// <summary>
/// Domain entity with business rules encapsulated inside the class (OOP Encapsulation).
/// See docs/02-dotnet-oops.md — "Rich domain model vs anemic model."
/// </summary>
public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public bool IsActive { get; set; } = true;

    public Category Category { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    /// <summary>
    /// POLYMORPHISM via behavior: Product knows how to validate itself.
    /// Controllers don't contain this logic — domain does.
    /// </summary>
    public bool CanFulfill(int quantity) => IsActive && StockQuantity >= quantity;

    public void ReduceStock(int quantity)
    {
        if (!CanFulfill(quantity))
            throw new InvalidOperationException($"Insufficient stock for product {Id}. Requested: {quantity}, Available: {StockQuantity}");

        StockQuantity -= quantity;
        MarkUpdated();
    }
}
