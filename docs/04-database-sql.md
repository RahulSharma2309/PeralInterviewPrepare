# Database & SQL — Complete Reference

> Raw SQL scripts: `database/scripts/`. EF Core mapping: `backend/PearlShop.Api/Infrastructure/`.

---

## Schema Design & Normalization

### Our Tables (3NF)

**File:** `database/scripts/01-schema.sql`

```
Categories ──< Products
Users ──< Orders ──< OrderItems >── Products
```

### Normal Forms — Interview Answers

| Form | Rule | Example in Our Schema |
|------|------|----------------------|
| **1NF** | Atomic values, no repeating groups | OrderItems table (not comma-separated product IDs in Orders) |
| **2NF** | No partial dependencies on composite key | OrderItems depends on full PK, not just OrderId alone |
| **3NF** | No transitive dependencies | CategoryName not stored in Products — only CategoryId FK |

### Why Not Denormalize?

We COULD store `CategoryName` in Products for faster reads. Trade-off:
- ✅ Faster SELECT (no JOIN)
- ❌ Update anomaly: rename category → update thousands of product rows
- **Our choice:** Normalize + JOIN + index (correctness over premature optimization)

---

## ACID Properties — Order Placement Example

**File:** `backend/PearlShop.Api/Application/Services/OrderService.cs` + `UnitOfWork.cs`

| Property | Meaning | How We Ensure It |
|----------|---------|-----------------|
| **Atomicity** | All or nothing | `SaveChangesAsync()` — one transaction |
| **Consistency** | Valid state before/after | `Product.ReduceStock()` throws if stock < 0 |
| **Isolation** | Concurrent orders don't interfere | Production: `UPDLOCK, ROWLOCK` in stored proc |
| **Durability** | Committed data survives crash | Database WAL/log |

**Stored procedure with explicit transaction:**

**File:** `database/scripts/02-queries.sql` → `sp_PlaceOrder`

```sql
BEGIN TRANSACTION;
BEGIN TRY
    -- Check stock with row lock
    SELECT @CurrentStock = StockQuantity FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = @ProductId;
    -- Insert order, insert items, reduce stock
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    ROLLBACK TRANSACTION;
    THROW;
END CATCH
```

---

## SQL Joins — With Examples

### INNER JOIN (most common)

**File:** `database/scripts/02-queries.sql` — Query 1

```sql
SELECT p.Name, c.Name AS CategoryName
FROM Products p
INNER JOIN Categories c ON p.CategoryId = c.Id
WHERE p.IsActive = 1;
```

**Maps to:** `ProductRepository.SearchAsync()` with `.Include(p => p.Category)`

### LEFT JOIN

```sql
-- Include products even if category was deleted (orphan products)
SELECT p.Name, c.Name AS CategoryName
FROM Products p
LEFT JOIN Categories c ON p.CategoryId = c.Id;
```

### When to Use Which

| Join | Returns |
|------|---------|
| INNER | Only matching rows from both tables |
| LEFT | All from left + matching from right (NULL if no match) |
| RIGHT | All from right + matching from left |
| FULL | All from both, NULL where no match |

---

## Subqueries

**File:** `database/scripts/02-queries.sql` — Query 2

```sql
SELECT o.Id, o.TotalAmount,
    (SELECT COUNT(*) FROM OrderItems oi WHERE oi.OrderId = o.Id) AS ItemCount
FROM Orders o
WHERE o.UserId = @UserId;
```

**Alternative with JOIN + GROUP BY:**

```sql
SELECT o.Id, o.TotalAmount, COUNT(oi.Id) AS ItemCount
FROM Orders o
LEFT JOIN OrderItems oi ON oi.OrderId = o.Id
WHERE o.UserId = @UserId
GROUP BY o.Id, o.TotalAmount;
```

**Interview answer:** *"Subquery is readable for simple counts; JOIN + GROUP BY scales better on large datasets. I'd check the execution plan."*

---

## Aggregation

**File:** `database/scripts/02-queries.sql` — Query 3

```sql
SELECT TOP 10 p.Name, SUM(oi.Quantity) AS TotalSold
FROM OrderItems oi
INNER JOIN Products p ON oi.ProductId = p.Id
INNER JOIN Orders o ON oi.OrderId = o.Id
WHERE o.Status NOT IN ('Cancelled')
GROUP BY p.Id, p.Name
ORDER BY TotalSold DESC;
```

---

## Indexing Strategy

### Indexes in Our Schema

**File:** `database/scripts/01-schema.sql`

```sql
CREATE INDEX IX_Products_CategoryId_IsActive ON Products(CategoryId, IsActive);
CREATE UNIQUE INDEX ... ON Users(Email);
CREATE INDEX IX_Orders_UserId ON Orders(UserId);
```

**File:** `backend/PearlShop.Api/Infrastructure/Data/ShopDbContext.cs`

```csharp
modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
modelBuilder.Entity<Product>().HasIndex(p => new { p.CategoryId, p.IsActive });
```

### When to Index

✅ Columns in WHERE clauses (Email, CategoryId, UserId)
✅ Columns in JOIN conditions (CategoryId, OrderId)
✅ Columns in ORDER BY (CreatedAt)

❌ Small tables (< 1000 rows)
❌ Columns with low cardinality (boolean IsActive alone)
❌ Write-heavy tables where read benefit is minimal

### Composite Index Rule

Index `(CategoryId, IsActive)` helps:
- `WHERE CategoryId = 1` ✅
- `WHERE CategoryId = 1 AND IsActive = 1` ✅
- `WHERE IsActive = 1` ❌ (leftmost prefix rule)

---

## Query Optimization — Interview Process

1. **Identify slow query** — APM/logs (Application Insights, Datadog)
2. **Check execution plan** — `SET STATISTICS IO ON` / EXPLAIN
3. **Look for:** Table scans, key lookups, missing indexes, implicit conversions
4. **Fix:** Add index, rewrite query, denormalize (last resort)
5. **Verify:** Compare logical reads before/after

### Common Anti-patterns

```sql
-- BAD: function on indexed column → index scan
WHERE LOWER(Email) = 'demo@pearlshop.com'

-- GOOD: store normalized, index raw column
WHERE Email = 'demo@pearlshop.com'

-- BAD: SELECT * when you need 2 columns
SELECT * FROM Products WHERE CategoryId = 1

-- GOOD: select only needed columns
SELECT Id, Name, Price FROM Products WHERE CategoryId = 1
```

---

## EF Core ↔ SQL Mapping

| EF Core | SQL Equivalent |
|---------|---------------|
| `.Include(p => p.Category)` | INNER JOIN Categories |
| `.AsNoTracking()` | Read-only, no change tracking overhead |
| `.Where(p => p.IsActive)` | WHERE IsActive = 1 |
| `.OrderByDescending(o => o.CreatedAt)` | ORDER BY CreatedAt DESC |
| `.SaveChangesAsync()` | COMMIT transaction |
| `.FindAsync(id)` | SELECT ... WHERE Id = @id |

**File:** `backend/PearlShop.Api/Infrastructure/Repositories/Repositories.cs`

```csharp
public async Task<IReadOnlyList<Product>> SearchAsync(...)
{
    var query = Context.Products
        .AsNoTracking()                    // Performance: read-only
        .Include(p => p.Category)          // JOIN Categories
        .Where(p => p.IsActive);

    if (!string.IsNullOrWhiteSpace(term))
        query = query.Where(p => p.Name.Contains(term));  // LIKE '%term%'

    return await query.OrderBy(p => p.Name).ToListAsync(ct);
}
```

---

## MSSQL vs MySQL vs SQLite — Trade-offs

| Feature | MSSQL | MySQL | SQLite (our dev DB) |
|---------|-------|-------|---------------------|
| Best for | Enterprise, .NET shops | Web apps, read-heavy | Dev/test, embedded |
| Locking | Row/page/table | Row (InnoDB) | Database-level write lock |
| Stored procs | Full T-SQL | Supported | Not supported |
| JSON support | Good | Good | Good |
| Cost | License (Azure SQL managed) | Open source | Free, file-based |

**Interview answer:** *"Pearl likely uses MSSQL or Azure SQL given .NET stack. Our project uses SQLite for zero-config dev, but all SQL scripts are MSSQL-compatible. Swapping is a connection string change + EF migrations."*

---

## Quick Revision Checklist

- [ ] Draw ER diagram from memory (5 tables, relationships)
- [ ] Write an INNER JOIN query for product search
- [ ] Explain ACID with order placement example
- [ ] Explain when you'd add an index vs not
- [ ] Explain EF Core `.Include()` vs raw JOIN
- [ ] Walk through `sp_PlaceOrder` stored procedure logic
