-- Pearl Shop Database Schema
-- NORMALIZATION: 3NF — no transitive dependencies, each fact stored once
-- See docs/04-database-sql.md for full explanation

-- ============================================================
-- 1. CATEGORIES (lookup table — avoids repeating category names)
-- ============================================================
CREATE TABLE Categories (
    Id          INT PRIMARY KEY IDENTITY(1,1),
    Name        NVARCHAR(100) NOT NULL,
    Slug        NVARCHAR(100) NOT NULL UNIQUE,  -- INDEX: unique slug for URL routing
    CreatedAt   DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2 NULL
);

-- ============================================================
-- 2. PRODUCTS (depends on Categories — FK enforces referential integrity)
-- ============================================================
CREATE TABLE Products (
    Id              INT PRIMARY KEY IDENTITY(1,1),
    Name            NVARCHAR(200) NOT NULL,
    Description     NVARCHAR(MAX),
    Price           DECIMAL(18,2) NOT NULL CHECK (Price >= 0),
    StockQuantity   INT NOT NULL DEFAULT 0 CHECK (StockQuantity >= 0),
    CategoryId      INT NOT NULL REFERENCES Categories(Id),
    IsActive        BIT NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2 NULL
);

-- COMPOSITE INDEX: product listing filtered by category + active status
CREATE INDEX IX_Products_CategoryId_IsActive ON Products(CategoryId, IsActive);

-- ============================================================
-- 3. USERS
-- ============================================================
CREATE TABLE Users (
    Id              INT PRIMARY KEY IDENTITY(1,1),
    Email           NVARCHAR(256) NOT NULL UNIQUE,  -- INDEX: login lookup
    PasswordHash    NVARCHAR(256) NOT NULL,
    FullName        NVARCHAR(200) NOT NULL,
    Role            NVARCHAR(50) NOT NULL DEFAULT 'Customer',
    CreatedAt       DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2 NULL
);

-- ============================================================
-- 4. ORDERS (transaction header)
-- ============================================================
CREATE TABLE Orders (
    Id              INT PRIMARY KEY IDENTITY(1,1),
    UserId          INT NOT NULL REFERENCES Users(Id),
    TotalAmount     DECIMAL(18,2) NOT NULL,
    Status          NVARCHAR(50) NOT NULL DEFAULT 'Pending',
    ShippingAddress NVARCHAR(500) NOT NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2 NULL
);

CREATE INDEX IX_Orders_UserId ON Orders(UserId);

-- ============================================================
-- 5. ORDER ITEMS (line items — 1:N with Orders, M:N bridge to Products)
-- ============================================================
CREATE TABLE OrderItems (
    Id          INT PRIMARY KEY IDENTITY(1,1),
    OrderId     INT NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
    ProductId   INT NOT NULL REFERENCES Products(Id),
    Quantity    INT NOT NULL CHECK (Quantity > 0),
    UnitPrice   DECIMAL(18,2) NOT NULL,  -- Snapshot price at time of order
    CreatedAt   DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2 NULL
);

CREATE INDEX IX_OrderItems_OrderId ON OrderItems(OrderId);
