using PearlShop.Api.Domain.Abstractions;

namespace PearlShop.Api.Domain.Entities;

/// <summary>
/// INHERITANCE: Order extends AuditableEntity which adds status workflow.
/// See Domain/Abstractions/AuditableEntity.cs
/// </summary>
public class Order : AuditableEntity
{
    public int UserId { get; set; }
    public decimal TotalAmount { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;

    public User User { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    /// <summary>
    /// Domain method — transaction boundary starts here in OrderService.
    /// ACID: Order + OrderItems + stock reduction must succeed or roll back together.
    /// </summary>
    public void RecalculateTotal()
    {
        TotalAmount = Items.Sum(i => i.UnitPrice * i.Quantity);
        MarkUpdated();
    }
}

public class OrderItem : BaseEntity
{
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public Order Order { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
