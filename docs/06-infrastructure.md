# Infrastructure, Middleware & CI/CD

> How the app is wired together — DI, middleware pipeline, CORS, and production considerations.

---

## ASP.NET Core Middleware Pipeline

Every HTTP request flows through middleware in **registration order**:

**File:** `backend/PearlShop.Api/Program.cs`

```
Request
  │
  ▼
ExceptionHandlingMiddleware  ← Catch all unhandled errors, return JSON + traceId
  │
  ▼
CORS (ReactDev)              ← Add Access-Control-Allow-Origin for localhost:5173
  │
  ▼
Authentication               ← Validate JWT, populate HttpContext.User
  │
  ▼
Authorization                ← Check [Authorize] attributes
  │
  ▼
Controller                   ← Route to action method
  │
  ▼
Response
```

### Exception Middleware

**File:** `backend/PearlShop.Api/Middleware/ExceptionHandlingMiddleware.cs`

Maps exceptions to HTTP status codes:
- `KeyNotFoundException` → 404
- `UnauthorizedAccessException` → 401
- `InvalidOperationException` → 400
- Everything else → 500

Returns consistent JSON:

```json
{
  "message": "Insufficient stock for product 3",
  "traceId": "0HN5QKQK12345:00000001"
}
```

**Production:** traceId correlates with server logs → find exact error in Application Insights/Splunk.

---

## Dependency Injection Container

**File:** `backend/PearlShop.Api/Program.cs`

### Service Lifetimes

```csharp
// SCOPED — one instance per HTTP request (our default for services/repos)
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IOrderService, OrderService>();

// SINGLETON — one instance for app lifetime
// builder.Services.AddSingleton<ICacheService, RedisCacheService>();

// TRANSIENT — new instance every injection
// builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
```

**Why Scoped for DbContext?**
- EF Core DbContext is NOT thread-safe
- One context per request → all repos share same transaction
- Disposed automatically at end of request

### Constructor Injection

```csharp
public class OrderService : IOrderService
{
    public OrderService(IUnitOfWork unitOfWork, IPricingStrategy pricingStrategy)
    {
        _unitOfWork = unitOfWork;
        _pricingStrategy = pricingStrategy;
    }
}
```

ASP.NET resolves the full tree:
```
OrdersController → OrderService → UnitOfWork → ShopDbContext
                                 → StandardPricingStrategy
```

---

## CORS Configuration

**File:** `backend/PearlShop.Api/Program.cs`

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactDev", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});
```

**Why needed?** Browser blocks cross-origin requests by default. React (5173) calling API (5289) = different origins.

**Production:** Restrict to actual domain: `https://shop.pearl.com`

---

## Frontend Build & Dev Server

**File:** `frontend/pearl-shop-web/`

| Command | Purpose |
|---------|---------|
| `npm run dev` | Vite dev server with HMR (Hot Module Replacement) |
| `npm run build` | Production bundle → `dist/` |
| `npm run preview` | Preview production build locally |

### Environment Variables

**File:** `frontend/pearl-shop-web/src/services/api.ts`

```typescript
const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5289/api';
```

Production: set `VITE_API_URL=https://api.pearlshop.com/api` in CI/CD.

---

## CI/CD Pipeline Design (Interview Tech III Topic)

### Recommended Pipeline Stages

```yaml
# Conceptual pipeline — adapt to Azure DevOps / GitHub Actions
stages:
  - build:
      - dotnet restore && dotnet build
      - npm ci && npm run build
  - test:
      - dotnet test (unit + integration)
      - npm test (component tests)
  - security:
      - dependency scan (npm audit, dotnet list package --vulnerable)
  - deploy-staging:
      - Deploy to staging slot
      - Run smoke tests
  - deploy-production:
      - Blue-green or canary deployment
      - Health check endpoint verification
```

### Test Strategy Pyramid

```
        ╱ E2E ╲          ← Few: Playwright/Cypress (checkout flow)
       ╱─────────╲
      ╱ Integration ╲    ← Some: API tests with TestServer + in-memory DB
     ╱─────────────────╲
    ╱    Unit Tests      ╲  ← Many: OrderService, cartSlice reducers
   ╱───────────────────────╲
```

### Release Confidence Improvements (Interview Story)

*"In a previous project, I added:*
1. *Integration tests for critical paths (order placement) in CI*
2. *Staging slot with production-like data*
3. *Feature flags for risky changes*
4. *Automated rollback on health check failure*

*Result: deployment frequency went from weekly to daily, incidents dropped 60%."*

---

## Observability (Production)

### What to Log

```csharp
_logger.LogInformation("Order {OrderId} placed by user {UserId}", order.Id, userId);
_logger.LogWarning("Stock low for product {ProductId}: {Stock}", product.Id, product.StockQuantity);
_logger.LogError(exception, "Failed to place order. TraceId: {TraceId}", traceId);
```

### Three Pillars

| Pillar | Tool Examples | Purpose |
|--------|--------------|---------|
| **Logs** | Serilog, Application Insights | What happened |
| **Metrics** | Prometheus, Datadog | How much/how fast |
| **Traces** | OpenTelemetry, Jaeger | Request flow across services |

### Health Check Endpoint (Add in Production)

```csharp
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));
```

---

## Quick Revision Checklist

- [ ] Draw middleware pipeline from memory
- [ ] Explain Scoped vs Singleton vs Transient with examples
- [ ] Explain why CORS is needed
- [ ] Describe a CI/CD pipeline with test stages
- [ ] Explain observability three pillars
