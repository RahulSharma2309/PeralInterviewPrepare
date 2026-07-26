# .NET OOP — Encapsulation, Inheritance, Polymorphism, Abstraction

> Every OOP concept is demonstrated in `backend/PearlShop.Api/Domain/`. Open files as you read.

---

## The Four Pillars — Mapped to Our Code

| Pillar | Definition | File in Project |
|--------|-----------|-----------------|
| **Encapsulation** | Hide internal state; expose behavior through methods | `Product.cs` → `CanFulfill()`, `ReduceStock()` |
| **Inheritance** | IS-A relationship; reuse base class behavior | `Order.cs` extends `AuditableEntity` |
| **Polymorphism** | Same interface, different implementations at runtime | `IPricingStrategy` → `StandardPricingStrategy` / `BulkDiscountPricingStrategy` |
| **Abstraction** | Hide complexity; expose essential interface | `IRepository<T>`, `IOrderService`, abstract `AuditableEntity` |

---

## 1. Encapsulation

### Definition

Bundle data + methods that operate on that data. **Control access** — don't let external code set invalid state.

### Bad (Anemic Model — Anti-pattern)

```csharp
// Controller directly manipulates entity fields — NO encapsulation
product.StockQuantity = product.StockQuantity - quantity;  // Can go negative!
```

### Good (Rich Domain Model — Our Approach)

**File:** `backend/PearlShop.Api/Domain/Entities/Product.cs`

```csharp
public class Product : BaseEntity
{
    public int StockQuantity { get; set; }

    // BEHAVIOR lives on the entity
    public bool CanFulfill(int quantity) => IsActive && StockQuantity >= quantity;

    public void ReduceStock(int quantity)
    {
        if (!CanFulfill(quantity))
            throw new InvalidOperationException($"Insufficient stock...");
        StockQuantity -= quantity;
        MarkUpdated();
    }
}
```

**Why this matters:**
- `OrderService` calls `product.ReduceStock(5)` — it can't accidentally set stock to -3
- Business rule "can't sell inactive products" lives in ONE place
- If rule changes, change Product.cs — not 5 controllers

**File:** `backend/PearlShop.Api/Domain/Entities/BaseEntity.cs`

```csharp
public abstract class BaseEntity
{
    public DateTime? UpdatedAt { get; set; }

    // ENCAPSULATION: Only entity controls its audit timestamp
    public void MarkUpdated() => UpdatedAt = DateTime.UtcNow;
}
```

External code can't set `UpdatedAt` to arbitrary values — must go through `MarkUpdated()`.

### Interview Answer

*"I prefer rich domain models where entities enforce their own invariants. In our e-commerce app, Product.CanFulfill() and ReduceStock() prevent overselling — the service layer orchestrates, but the domain layer validates."*

---

## 2. Inheritance

### Definition

A class **inherits** properties and methods from a base class. Use for genuine **IS-A** relationships.

### Where in Our Code

**File:** `backend/PearlShop.Api/Domain/Abstractions/AuditableEntity.cs`

```csharp
public abstract class AuditableEntity : BaseEntity
{
    public string Status { get; protected set; } = "Pending";

    public virtual void MarkConfirmed() { ... }
    public virtual void MarkShipped() { ... }
    public virtual void MarkCancelled() { ... }
}
```

**File:** `backend/PearlShop.Api/Domain/Entities/Order.cs`

```csharp
public class Order : AuditableEntity
{
    public int UserId { get; set; }
    public decimal TotalAmount { get; set; }
    // Inherits: Id, CreatedAt, UpdatedAt, Status, MarkConfirmed(), etc.
}
```

### Inheritance Chain

```
BaseEntity (Id, CreatedAt, UpdatedAt, MarkUpdated)
    └── AuditableEntity (Status, MarkConfirmed, MarkShipped, MarkCancelled)
            └── Order (UserId, TotalAmount, Items, RecalculateTotal)
```

### When NOT to Use Inheritance

`Product` does NOT inherit `AuditableEntity` — products don't have order-style status workflows. Forcing inheritance would violate Liskov Substitution Principle.

### `virtual` / `override` — Extensibility Hook

```csharp
public virtual void MarkConfirmed() { ... }  // Can be overridden in subclass
```

If we later add `SubscriptionOrder : Order`, it could override `MarkConfirmed()` with subscription-specific logic.

### Interview Answer

*"I use inheritance sparingly for true IS-A relationships. Order IS-A auditable entity with status transitions. Product is NOT — it has different lifecycle concerns, so it only extends BaseEntity."*

---

## 3. Polymorphism

### Definition

**Same interface, different behavior** at runtime. The caller doesn't know (or care) which implementation it's using.

### Strategy Pattern — Runtime Polymorphism

**File:** `backend/PearlShop.Api/Application/Interfaces/IApplicationServices.cs`

```csharp
public interface IPricingStrategy
{
    decimal CalculateLineTotal(decimal unitPrice, int quantity);
    string StrategyName { get; }
}
```

**File:** `backend/PearlShop.Api/Application/Services/Pricing/PricingStrategies.cs`

```csharp
public class StandardPricingStrategy : IPricingStrategy
{
    public decimal CalculateLineTotal(decimal unitPrice, int quantity) =>
        unitPrice * quantity;
}

public class BulkDiscountPricingStrategy : IPricingStrategy
{
    public decimal CalculateLineTotal(decimal unitPrice, int quantity)
    {
        var total = unitPrice * quantity;
        return quantity >= 5 ? total * 0.90m : total;  // 10% bulk discount
    }
}
```

**File:** `backend/PearlShop.Api/Application/Services/OrderService.cs`

```csharp
public class OrderService : IOrderService
{
    private readonly IPricingStrategy _pricingStrategy;  // Could be ANY implementation

    // At runtime, DI injects StandardPricingStrategy (or BulkDiscount)
    var lineTotal = _pricingStrategy.CalculateLineTotal(product.Price, line.Quantity);
}
```

**File:** `backend/PearlShop.Api/Program.cs`

```csharp
builder.Services.AddScoped<IPricingStrategy, StandardPricingStrategy>();
// Swap to BulkDiscountPricingStrategy without changing OrderService!
```

### Interface Polymorphism — Repository

```csharp
IProductRepository products = new ProductRepository(context);
IOrderRepository orders = new OrderRepository(context);
// Both implement IRepository<T> — generic CRUD works on either
```

### Interview Answer

*"Polymorphism lets me swap pricing strategies at the DI container level. OrderService depends on IPricingStrategy, not a concrete class — Open/Closed Principle. Adding BlackFridayPricingStrategy requires zero changes to OrderService."*

---

## 4. Abstraction

### Definition

Hide implementation complexity; expose only what the consumer needs.

### Abstract Class vs Interface

| Abstract Class | Interface |
|---------------|-----------|
| Can have implementation | Only contracts (C# 8+ default impl) |
| Single inheritance | Multiple interfaces |
| IS-A relationship | CAN-DO capability |
| Example: `AuditableEntity` | Example: `IOrderService`, `IRepository<T>` |

### Abstract Class Example

**File:** `backend/PearlShop.Api/Domain/Abstractions/AuditableEntity.cs`

```csharp
public abstract class AuditableEntity : BaseEntity
{
    // Abstract class — cannot instantiate directly
    // Must create Order : AuditableEntity
}
```

You never `new AuditableEntity()` — it's a template for subclasses.

### Interface Abstraction Layers

```
Controller → IOrderService → OrderService → IUnitOfWork → UnitOfWork → ShopDbContext
```

Each layer only knows the interface above it, not the implementation details.

**File:** `backend/PearlShop.Api/Controllers/ApiControllers.cs`

```csharp
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;  // Doesn't know about EF Core, SQL, etc.

    public async Task<IActionResult> PlaceOrder([FromBody] CreateOrderDto dto)
    {
        var result = await _orderService.PlaceOrderAsync(userId, dto);
        return CreatedAtAction(...);
    }
}
```

Controller is **abstracted** from database, pricing logic, stock management.

---

## Sync vs Async — Critical Interview Topic

### Synchronous (Blocks Thread)

```csharp
// BAD in ASP.NET — blocks thread pool thread while waiting for DB
var product = _context.Products.Find(id);  // Thread sits idle
```

### Asynchronous (Releases Thread)

**File:** `backend/PearlShop.Api/Application/Services/OrderService.cs`

```csharp
public async Task<OrderResultDto> PlaceOrderAsync(...)
{
    var product = await _unitOfWork.Products.GetByIdAsync(line.ProductId, ct);
    // Thread returns to pool while DB query runs
    // When DB responds, execution resumes on any available thread
    await _unitOfWork.SaveChangesAsync(ct);
}
```

### Rules

1. **Async all the way** — don't mix `await` with `.Result` or `.Wait()` (deadlock risk)
2. **Pass CancellationToken** — allows request cancellation on client disconnect
3. **Suffix methods with Async** — C# convention
4. **Return Task<T>, not void** — except event handlers

### When Sync Is OK

- CPU-bound work on small data (mapping DTOs in memory)
- `Task.CompletedTask` for sync paths in async interface methods

**File:** `backend/PearlShop.Api/Infrastructure/Repositories/Repositories.cs`

```csharp
public virtual Task UpdateAsync(T entity, CancellationToken ct = default)
{
    DbSet.Update(entity);  // Sync operation — no I/O
    return Task.CompletedTask;  // Satisfies async interface
}
```

---

## C# / .NET Core Specifics for Interview

### Records for DTOs

**File:** `backend/PearlShop.Api/Application/DTOs/Dtos.cs`

```csharp
public record ProductDto(int Id, string Name, decimal Price, ...);
// Immutable by default, value equality, deconstruction
```

### Dependency Injection Lifetimes

**File:** `backend/PearlShop.Api/Program.cs`

| Lifetime | When Created | Use For |
|----------|-------------|---------|
| `Singleton` | Once per app | Caches, config |
| `Scoped` | Once per HTTP request | DbContext, UnitOfWork, Services |
| `Transient` | Every injection | Lightweight stateless helpers |

Our services use **Scoped** — one DbContext per request, disposed after response.

### Middleware Pipeline Order

```csharp
app.UseMiddleware<ExceptionHandlingMiddleware>();  // 1. Catch all errors
app.UseCors("ReactDev");                              // 2. CORS headers
app.UseAuthentication();                              // 3. Who are you?
app.UseAuthorization();                               // 4. What can you do?
app.MapControllers();                                 // 5. Route to controller
```

Order matters! Authentication before Authorization. Exception handler first to catch everything.

---

## Quick Revision Checklist

- [ ] Open `Product.cs` — explain encapsulation with ReduceStock
- [ ] Open `AuditableEntity.cs` + `Order.cs` — explain inheritance chain
- [ ] Open `PricingStrategies.cs` — explain polymorphism via Strategy pattern
- [ ] Open `IRepositories.cs` — explain abstraction via interfaces
- [ ] Open `OrderService.cs` — explain async/await flow
- [ ] Open `Program.cs` — explain DI registration and middleware order
