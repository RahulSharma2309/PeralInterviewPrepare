# Troubleshooting & Production Debugging

> Tech II & III focus: how you diagnose flaky behavior, slow endpoints, and memory leaks.

---

## Debugging Methodology (Your Interview Framework)

When they ask *"Tell me about a production bug you fixed"*, use this structure:

```
1. DETECT    → How did you know something was wrong?
2. TRIAGE    → Severity? User impact? Rollback needed?
3. ISOLATE   → Reproduce locally/staging? Narrow scope?
4. DIAGNOSE  → Root cause analysis
5. FIX       → Code fix + verification
6. PREVENT   → Monitoring, tests, runbook
```

---

## Scenario 1: Slow API Endpoint

### Symptoms
- `GET /api/products` p95 latency jumped from 200ms to 3 seconds
- Users report slow page loads

### Investigation Steps

**1. Check APM dashboard (Application Insights / Datadog)**
```
/products endpoint: p95 = 2800ms (was 180ms)
Database dependency: 2700ms of that time
```

**2. Identify the query**
```csharp
// Enable EF Core logging in development
options.LogTo(Console.WriteLine, LogLevel.Information);
```

Output:
```sql
SELECT p.*, c.* FROM Products p
INNER JOIN Categories c ON p.CategoryId = c.Id
WHERE p.IsActive = 1 AND p.Name LIKE '%laptop%'
-- Table scan! 500K rows examined
```

**3. Check execution plan**
```sql
SET STATISTICS IO ON;
-- Logical reads: 45,000 (should be < 100)
```

**4. Root cause:** Missing index on `Products.Name` for LIKE queries. Table grew from 1K to 500K rows.

**5. Fix:**
```sql
CREATE INDEX IX_Products_Name ON Products(Name);
-- Or full-text index for LIKE '%term%' searches
```

**6. Verify:** p95 drops to 150ms. Add index to migration.

**7. Prevent:** Add query performance test in CI. Alert when p95 > 500ms.

### Our Code Reference

**File:** `backend/PearlShop.Api/Infrastructure/Repositories/Repositories.cs`

The `SearchAsync` method uses `.Include()` + `.Where()` — would need index as data grows.

---

## Scenario 2: Double Order / Race Condition

### Symptoms
- Customer charged twice for same order
- Two identical orders in database with same timestamp

### Investigation

**1. Reproduce:** Two simultaneous POST /api/orders requests with same cart.

**2. Root cause:** Check-then-act race condition:

```csharp
// Thread A: reads StockQuantity = 1
// Thread B: reads StockQuantity = 1
// Thread A: sets StockQuantity = 0, saves
// Thread B: sets StockQuantity = -1, saves (or both create orders!)
var product = await GetByIdAsync(id);
if (product.StockQuantity >= quantity)  // Both pass this check!
    product.StockQuantity -= quantity;
```

**3. Fix options:**

```sql
-- Option A: Pessimistic locking (stored procedure)
SELECT StockQuantity FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = @Id;

-- Option B: Optimistic concurrency
UPDATE Products SET StockQuantity = StockQuantity - @Qty, RowVersion = @NewVersion
WHERE Id = @Id AND RowVersion = @ExpectedVersion;
-- If rows affected = 0 → retry or fail

-- Option C: Idempotency key
-- Client sends Idempotency-Key header → server deduplicates
```

**4. Our project reference:**

**File:** `backend/PearlShop.Api/Domain/Entities/Product.cs` — `ReduceStock()` validates but doesn't lock. Production would add concurrency token:

```csharp
public class Product : BaseEntity
{
    [Timestamp]
    public byte[] RowVersion { get; set; }  // EF optimistic concurrency
}
```

---

## Scenario 3: Memory Leak in React

### Symptoms
- Browser tab memory grows over time (200MB → 1GB)
- UI becomes sluggish after 30 minutes of use

### Investigation

**1. Chrome DevTools → Memory → Take heap snapshot**

**2. Look for:** Detached DOM nodes, growing arrays, uncleared intervals

**3. Common causes in React:**

```typescript
// BUG: No cleanup in useEffect
useEffect(() => {
  const interval = setInterval(pollOrders, 5000);
  // Missing: return () => clearInterval(interval);
}, []);

// BUG: State update on unmounted component
useEffect(() => {
  fetchProducts().then(data => setProducts(data));
  // Missing: cancelled flag or AbortController
}, []);
```

**4. Our code — CORRECT pattern:**

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx`

```typescript
useEffect(() => {
  let cancelled = false;
  fetchProducts().then(data => {
    if (!cancelled) setProducts(data);  // ✅ Guard
  });
  return () => { cancelled = true; };    // ✅ Cleanup
}, [search]);
```

---

## Scenario 4: JWT Token Expired Mid-Session

### Symptoms
- User browsing products fine, checkout fails with 401
- Console: "Unauthorized"

### Fix Pattern

```typescript
// api.ts — intercept 401 responses
async function handleResponse<T>(response: Response): Promise<T> {
  if (response.status === 401) {
    localStorage.removeItem('token');
    window.location.href = '/login';  // Or dispatch logout action
    throw new Error('Session expired');
  }
  // ...
}
```

**Production:** Refresh token flow — short access token (15 min) + long refresh token (7 days).

---

## Scenario 5: Flaky Integration Test

### Symptoms
- CI fails 20% of the time on order placement test
- Same test passes locally always

### Investigation

**1. Root cause:** Test doesn't wait for async DB commit before asserting.

```csharp
// BAD
await client.PostAsync("/api/orders", content);
var orders = await client.GetAsync("/api/orders/my");  // Race! Order may not be committed yet

// GOOD
var response = await client.PostAsync("/api/orders", content);
response.StatusCode.Should().Be(HttpStatusCode.Created);
var created = await response.Content.ReadFromJsonAsync<OrderResultDto>();
var orders = await client.GetAsync("/api/orders/my");
orders.Should().Contain(o => o.Id == created.OrderId);
```

---

## Logging & Correlation

### Structured Logging

```csharp
using var scope = _logger.BeginScope(new Dictionary<string, object>
{
    ["UserId"] = userId,
    ["OrderId"] = orderId
});
_logger.LogInformation("Processing order payment");
// All logs in this scope include UserId and OrderId
```

### Trace Correlation

Our middleware returns `traceId` in error responses:

**File:** `backend/PearlShop.Api/Middleware/ExceptionHandlingMiddleware.cs`

```csharp
var traceId = context.TraceIdentifier;
_logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", traceId);
```

Search logs by traceId → see full request lifecycle across services.

---

## Interview Story Template

> **Situation:** Production checkout endpoint started returning 500 errors for 15% of orders during Black Friday.
>
> **Task:** I was on-call. ~500 affected orders in 30 minutes.
>
> **Action:**
> 1. Checked APM — all failures in OrderService.PlaceOrderAsync with `InvalidOperationException: Insufficient stock`
> 2. But customers reported items showing as in-stock on the product page
> 3. Root cause: cache (Redis) showed stale stock counts. Product page read from cache; order placement read from DB
> 4. Immediate fix: bypass cache for stock checks in OrderService
> 5. Long-term: cache invalidation on stock change events + optimistic UI with server validation
>
> **Result:** Error rate dropped to 0% within 10 minutes. Added integration test for cache-DB consistency. No recurrence.

---

## Quick Revision Checklist

- [ ] Memorize the 6-step debugging framework (Detect → Prevent)
- [ ] Explain race condition in stock reduction + 3 fix options
- [ ] Explain useEffect cleanup for memory leaks
- [ ] Explain traceId correlation for distributed debugging
- [ ] Prepare YOUR real production bug story using STAR format
