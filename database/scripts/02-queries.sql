-- Pearl Shop — Interview SQL Queries
-- Each query maps to a method in backend/PearlShop.Api/Infrastructure/Repositories/

-- ============================================================
-- QUERY 1: Product Search with JOIN (maps to ProductRepository.SearchAsync)
-- ============================================================
-- INNER JOIN: only products WITH a valid category
-- LEFT JOIN alternative: include products even if category deleted (orphan products)
SELECT
    p.Id,
    p.Name,
    p.Description,
    p.Price,
    p.StockQuantity,
    c.Name AS CategoryName,
    p.IsActive
FROM Products p
INNER JOIN Categories c ON p.CategoryId = c.Id
WHERE p.IsActive = 1
  AND (@SearchTerm IS NULL OR p.Name LIKE '%' + @SearchTerm + '%' OR p.Description LIKE '%' + @SearchTerm + '%')
  AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
ORDER BY p.Name;

-- ============================================================
-- QUERY 2: User Order History with item count (SUBQUERY)
-- ============================================================
SELECT
    o.Id,
    o.TotalAmount,
    o.Status,
    o.CreatedAt,
    (SELECT COUNT(*) FROM OrderItems oi WHERE oi.OrderId = o.Id) AS ItemCount
FROM Orders o
WHERE o.UserId = @UserId
ORDER BY o.CreatedAt DESC;

-- ============================================================
-- QUERY 3: Top Selling Products (AGGREGATION + GROUP BY + JOIN)
-- Interview: "How would you find best sellers?"
-- ============================================================
SELECT TOP 10
    p.Id,
    p.Name,
    SUM(oi.Quantity) AS TotalSold,
    SUM(oi.Quantity * oi.UnitPrice) AS Revenue
FROM OrderItems oi
INNER JOIN Products p ON oi.ProductId = p.Id
INNER JOIN Orders o ON oi.OrderId = o.Id
WHERE o.Status NOT IN ('Cancelled')
GROUP BY p.Id, p.Name
ORDER BY TotalSold DESC;

-- ============================================================
-- QUERY 4: Low Stock Alert (WHERE + business logic in SQL)
-- ============================================================
SELECT Id, Name, StockQuantity
FROM Products
WHERE StockQuantity < 10 AND IsActive = 1
ORDER BY StockQuantity ASC;

-- ============================================================
-- QUERY 5: Order Placement — STORED PROCEDURE with TRANSACTION
-- ACID: All steps succeed or all roll back
-- Maps to OrderService.PlaceOrderAsync transaction boundary
-- ============================================================
CREATE OR ALTER PROCEDURE sp_PlaceOrder
    @UserId INT,
    @ShippingAddress NVARCHAR(500),
    @ProductId INT,
    @Quantity INT,
    @OrderId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        -- Check stock with row lock (prevent race condition)
        DECLARE @CurrentStock INT, @Price DECIMAL(18,2), @ProductName NVARCHAR(200);

        SELECT @CurrentStock = StockQuantity, @Price = Price, @ProductName = Name
        FROM Products WITH (UPDLOCK, ROWLOCK)
        WHERE Id = @ProductId AND IsActive = 1;

        IF @CurrentStock IS NULL
            THROW 50001, 'Product not found', 1;

        IF @CurrentStock < @Quantity
            THROW 50002, 'Insufficient stock', 1;

        -- Create order
        INSERT INTO Orders (UserId, TotalAmount, Status, ShippingAddress)
        VALUES (@UserId, @Price * @Quantity, 'Confirmed', @ShippingAddress);

        SET @OrderId = SCOPE_IDENTITY();

        -- Create line item
        INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
        VALUES (@OrderId, @ProductId, @Quantity, @Price);

        -- Reduce stock
        UPDATE Products SET StockQuantity = StockQuantity - @Quantity, UpdatedAt = GETUTCDATE()
        WHERE Id = @ProductId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;

-- ============================================================
-- QUERY 6: Index Analysis — find missing indexes (DBA interview question)
-- ============================================================
-- In production, use SQL Server DMVs:
-- SELECT * FROM sys.dm_db_missing_index_details;
-- EXPLAIN plan: SET STATISTICS IO ON; then run query and check logical reads

-- ============================================================
-- QUERY 7: EXPLAIN-style optimization example
-- BAD: function on indexed column prevents index use
-- SELECT * FROM Users WHERE LOWER(Email) = 'demo@pearlshop.com';
-- GOOD: store email lowercase, index on Email column directly
-- SELECT * FROM Users WHERE Email = 'demo@pearlshop.com';
