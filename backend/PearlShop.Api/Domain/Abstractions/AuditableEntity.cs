using PearlShop.Api.Domain.Entities;

namespace PearlShop.Api.Domain.Abstractions;

/// <summary>
/// INHERITANCE + ABSTRACTION: Shared status workflow for auditable entities.
/// Order inherits this; Product does not — intentional hierarchy design.
///
/// Interview answer: "I use inheritance sparingly for true IS-A relationships.
/// Order IS-A auditable entity with status transitions; Product is not."
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public string Status { get; protected set; } = "Pending";

    public virtual void MarkConfirmed()
    {
        if (Status != "Pending")
            throw new InvalidOperationException($"Cannot confirm order in status {Status}");
        Status = "Confirmed";
        MarkUpdated();
    }

    public virtual void MarkShipped()
    {
        if (Status != "Confirmed")
            throw new InvalidOperationException($"Cannot ship order in status {Status}");
        Status = "Shipped";
        MarkUpdated();
    }

    public virtual void MarkCancelled()
    {
        if (Status is "Shipped" or "Delivered")
            throw new InvalidOperationException("Cannot cancel shipped/delivered order");
        Status = "Cancelled";
        MarkUpdated();
    }
}
