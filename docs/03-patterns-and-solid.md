# Design Patterns & SOLID Principles

> Patterns are not cargo cult — each one in this project solves a specific problem. Open referenced files.

---

## SOLID Principles — With Code References

### S — Single Responsibility Principle

> A class should have one reason to change.

| Class | Single Responsibility | Would Violate If... |
|-------|----------------------|---------------------|
| `OrdersController` | HTTP request/response | Also contained SQL queries |
| `OrderService` | Order business orchestration | Also generated JWT tokens |
| `ProductRepository` | Product data access | Also sent emails |
| `TokenService` | JWT generation | Also validated passwords |

**File:** `backend/PearlShop.Api/Controllers/ApiControllers.cs` — Controller is THIN:

```csharp
public async Task<IActionResult> PlaceOrder([FromBody] CreateOrderDto dto)
{
    var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var result = await _orderService.PlaceOrderAsync(userId, dto);  // Delegate to service
    return CreatedAtAction(...);  // HTTP concern only
}
```

---

### O — Open/Closed Principle

> Open for extension, closed for modification.

**File:** `backend/PearlShop.Api/Application/Services/Pricing/PricingStrategies.cs`

Adding a new pricing strategy:
1. Create `BlackFridayPricingStrategy : IPricingStrategy` ✅
2. Register in DI container ✅
3. **Do NOT modify OrderService** ✅

```csharp
// Program.cs — swap implementation without code changes elsewhere
builder.Services.AddScoped<IPricingStrategy, BulkDiscountPricingStrategy>();
```

---

### L — Liskov Substitution Principle

> Subtypes must be substitutable for their base types.

`Order : AuditableEntity` — anywhere you expect `AuditableEntity`, Order works correctly:
- `MarkConfirmed()` respects state transitions
- Doesn't throw unexpected exceptions
- Doesn't weaken preconditions

**Violation example (we avoid):** If `Order.MarkCancelled()` silently failed while base class threw — callers couldn't treat them interchangeably.

---

### I — Interface Segregation Principle

> Clients shouldn't depend on interfaces they don't use.

We DON'T have one giant `IShopRepository` with 30 methods. Instead:

**File:** `backend/PearlShop.Api/Domain/Interfaces/IRepositories.cs`

```csharp
public interface IProductRepository : IRepository<Product>
{
    Task<IReadOnlyList<Product>> SearchAsync(...);  // Product-specific
}

public interface IOrderRepository : IRepository<Order>
{
    Task<IReadOnlyList<Order>> GetByUserIdAsync(...);  // Order-specific
}
```

`ProductService` only injects `IUnitOfWork` → uses `.Products`, never sees order methods.

---

### D — Dependency Inversion Principle

> Depend on abstractions, not concretions.

**File:** `backend/PearlShop.Api/Application/Services/OrderService.cs`

```csharp
public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;           // Interface, not ShopDbContext
    private readonly IPricingStrategy _pricingStrategy; // Interface, not StandardPricingStrategy
}
```

High-level `OrderService` doesn't know about EF Core, SQLite, or which pricing strategy is active.

---

## Design Patterns in This Project

### 1. Repository Pattern

**Problem:** Business logic directly coupled to EF Core → hard to test, hard to swap databases.

**Solution:** Abstract data access behind interfaces.

**File:** `backend/PearlShop.Api/Infrastructure/Repositories/Repositories.cs`

```
OrderService → IProductRepository → ProductRepository → ShopDbContext → SQLite
```

**Benefits:**
- Unit test OrderService with mock repositories
- Swap SQLite → MSSQL by changing DI registration
- Centralize query logic (SearchAsync, GetByIdWithCategoryAsync)

**Interview caveat:** *"Generic repository is debated — some say it's over-abstraction. I use generic for CRUD, specialized methods for complex queries. That's the pragmatic middle ground."*

---

### 2. Unit of Work Pattern

**Problem:** Order placement touches Products + Orders + OrderItems — need atomic commit.

**File:** `backend/PearlShop.Api/Infrastructure/Repositories/UnitOfWork.cs`

```csharp
public class UnitOfWork : IUnitOfWork
{
    // Single DbContext shared across all repos in this request
    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }
    public IUserRepository Users { get; }

    public async Task<int> SaveChangesAsync(CancellationToken ct) =>
        await _context.SaveChangesAsync(ct);  // ONE transaction
}
```

**Flow in OrderService:**
1. Reduce stock on Product (tracked by EF)
2. Add Order + OrderItems (tracked by EF)
3. `SaveChangesAsync()` — all or nothing (ACID)

---

### 3. Strategy Pattern

**Problem:** Pricing rules change (standard, bulk, seasonal) without modifying order logic.

**Files:**
- Interface: `Application/Interfaces/IApplicationServices.cs` → `IPricingStrategy`
- Implementations: `Application/Services/Pricing/PricingStrategies.cs`
- Consumer: `Application/Services/OrderService.cs`
- Registration: `Program.cs`

---

### 4. Dependency Injection (IoC Container)

**Problem:** Manual `new OrderService(new UnitOfWork(new ShopDbContext(...)))` — untestable, tightly coupled.

**File:** `backend/PearlShop.Api/Program.cs`

```csharp
builder.Services.AddDbContext<ShopDbContext>(...);
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPricingStrategy, StandardPricingStrategy>();
```

ASP.NET Core container resolves the full dependency tree automatically per request.

---

### 5. DTO Pattern (Data Transfer Object)

**Problem:** Don't expose domain entities directly via API — over-posting, circular references, leaking internals.

**File:** `backend/PearlShop.Api/Application/DTOs/Dtos.cs`

```csharp
public record ProductDto(int Id, string Name, decimal Price, ...);
// API returns this — NOT the Product entity with navigation properties
```

Mapping happens in `ProductService.MapToDto()`.

---

### 6. Middleware Pattern

**Problem:** Cross-cutting concerns (error handling, logging, auth) shouldn't be duplicated in every controller.

**File:** `backend/PearlShop.Api/Middleware/ExceptionHandlingMiddleware.cs`

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try { await _next(context); }
    catch (Exception ex) { await HandleExceptionAsync(context, ex); }
}
```

Every request passes through this pipeline — consistent error format with traceId.

---

## Layered Architecture

```
┌─────────────────────────────────────┐
│  Controllers (HTTP)                 │  ← ApiControllers.cs
├─────────────────────────────────────┤
│  Application (Services, DTOs)       │  ← OrderService, ProductService
├─────────────────────────────────────┤
│  Domain (Entities, Interfaces)      │  ← Product, IRepository
├─────────────────────────────────────┤
│  Infrastructure (EF, Repos, JWT)    │  ← Repositories, ShopDbContext
└─────────────────────────────────────┘
```

**Dependency rule:** Each layer only references layers below it. Domain has ZERO dependencies on Infrastructure.

---

## Quick Revision Checklist

- [ ] Name all 5 SOLID principles with a code example for each
- [ ] Explain Repository + Unit of Work together (order placement flow)
- [ ] Explain Strategy pattern swap in Program.cs
- [ ] Draw the layered architecture from memory
- [ ] Explain why DTOs exist (don't return entities)
