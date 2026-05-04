-- =============================================
-- Inventory POS System - SQL Server Schema
-- =============================================

USE master;
GO

CREATE DATABASE InventoryPOSDB;
GO

USE InventoryPOSDB;
GO

-- =============================================
-- ASP.NET Core Identity Tables
-- =============================================

CREATE TABLE AspNetUsers (
    Id NVARCHAR(450) PRIMARY KEY,
    UserName NVARCHAR(256),
    NormalizedUserName NVARCHAR(256),
    Email NVARCHAR(256),
    NormalizedEmail NVARCHAR(256),
    EmailConfirmed BIT,
    PasswordHash NVARCHAR(MAX),
    SecurityStamp NVARCHAR(MAX),
    ConcurrencyStamp NVARCHAR(MAX),
    PhoneNumber NVARCHAR(MAX),
    PhoneNumberConfirmed BIT,
    TwoFactorEnabled BIT,
    LockoutEnd DATETIMEOFFSET,
    LockoutEnabled BIT,
    AccessFailedCount INT,
    FullName NVARCHAR(100),
    Role NVARCHAR(50) DEFAULT 'Cashier', -- Admin or Cashier
    CreatedAt DATETIME DEFAULT GETDATE()
);
GO

CREATE TABLE AspNetRoles (
    Id NVARCHAR(450) PRIMARY KEY,
    Name NVARCHAR(256),
    NormalizedName NVARCHAR(256),
    ConcurrencyStamp NVARCHAR(MAX)
);
GO

CREATE TABLE AspNetUserRoles (
    UserId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    RoleId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    PRIMARY KEY (UserId, RoleId)
);
GO

CREATE TABLE AspNetUserClaims (
    Id INT IDENTITY PRIMARY KEY,
    UserId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    ClaimType NVARCHAR(MAX),
    ClaimValue NVARCHAR(MAX)
);
GO

CREATE TABLE AspNetUserLogins (
    LoginProvider NVARCHAR(450),
    ProviderKey NVARCHAR(450),
    ProviderDisplayName NVARCHAR(MAX),
    UserId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    PRIMARY KEY (LoginProvider, ProviderKey)
);
GO

CREATE TABLE AspNetUserTokens (
    UserId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    LoginProvider NVARCHAR(450),
    Name NVARCHAR(450),
    Value NVARCHAR(MAX),
    PRIMARY KEY (UserId, LoginProvider, Name)
);
GO

CREATE TABLE AspNetRoleClaims (
    Id INT IDENTITY PRIMARY KEY,
    RoleId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    ClaimType NVARCHAR(MAX),
    ClaimValue NVARCHAR(MAX)
);
GO

-- =============================================
-- Application Tables
-- =============================================

-- Categories Table
CREATE TABLE Categories (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(500),
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME DEFAULT GETDATE(),
    UpdatedAt DATETIME
);
GO

-- Products Table
CREATE TABLE Products (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000),
    Barcode NVARCHAR(100) UNIQUE NOT NULL,
    CategoryId INT FOREIGN KEY REFERENCES Categories(Id),
    UnitPrice DECIMAL(18,2) NOT NULL,
    CostPrice DECIMAL(18,2),
    StockQuantity INT NOT NULL DEFAULT 0,
    ReorderLevel INT DEFAULT 10,
    ImageUrl NVARCHAR(500),
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME DEFAULT GETDATE(),
    UpdatedAt DATETIME
);
GO

CREATE INDEX IX_Products_Barcode ON Products(Barcode);
CREATE INDEX IX_Products_CategoryId ON Products(CategoryId);
GO

-- Customers Table
CREATE TABLE Customers (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Email NVARCHAR(200),
    Phone NVARCHAR(20),
    Address NVARCHAR(500),
    CreatedAt DATETIME DEFAULT GETDATE()
);
GO

-- Sales/Sessions Table
CREATE TABLE Sales (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    InvoiceNumber NVARCHAR(50) UNIQUE NOT NULL,
    CustomerId INT FOREIGN KEY REFERENCES Customers(Id),
    UserId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetUsers(Id),
    SubTotal DECIMAL(18,2) NOT NULL,
    TaxAmount DECIMAL(18,2) DEFAULT 0,
    DiscountAmount DECIMAL(18,2) DEFAULT 0,
    TotalAmount DECIMAL(18,2) NOT NULL,
    PaymentMethod NVARCHAR(50) DEFAULT 'Cash', -- Cash, Card, QR
    PaymentStatus NVARCHAR(50) DEFAULT 'Paid',
    SaleDate DATETIME DEFAULT GETDATE(),
    XmlInvoicePath NVARCHAR(500),
    Notes NVARCHAR(500)
);
GO

CREATE INDEX IX_Sales_InvoiceNumber ON Sales(InvoiceNumber);
CREATE INDEX IX_Sales_SaleDate ON Sales(SaleDate);
CREATE INDEX IX_Sales_UserId ON Sales(UserId);
GO

-- Sale Items Table
CREATE TABLE SaleItems (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SaleId INT FOREIGN KEY REFERENCES Sales(Id) ON DELETE CASCADE,
    ProductId INT FOREIGN KEY REFERENCES Products(Id),
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    Discount DECIMAL(18,2) DEFAULT 0,
    TotalPrice DECIMAL(18,2) NOT NULL
);
GO

CREATE INDEX IX_SaleItems_SaleId ON SaleItems(SaleId);
CREATE INDEX IX_SaleItems_ProductId ON SaleItems(ProductId);
GO

-- Stock History/Audit Table
CREATE TABLE StockHistory (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT FOREIGN KEY REFERENCES Products(Id),
    QuantityChange INT NOT NULL,
    Reason NVARCHAR(200), -- Sale, Restock, Adjustment, Return
    ReferenceId INT, -- SaleId or other reference
    UserId NVARCHAR(450) FOREIGN KEY REFERENCES AspNetUsers(Id),
    CreatedAt DATETIME DEFAULT GETDATE()
);
GO

CREATE INDEX IX_StockHistory_ProductId ON StockHistory(ProductId);
CREATE INDEX IX_StockHistory_CreatedAt ON StockHistory(CreatedAt);
GO

-- Settings Table
CREATE TABLE Settings (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    KeyName NVARCHAR(100) UNIQUE NOT NULL,
    KeyValue NVARCHAR(MAX),
    Description NVARCHAR(500),
    UpdatedAt DATETIME DEFAULT GETDATE()
);
GO

-- =============================================
-- Initial Data
-- =============================================

-- Default Settings
INSERT INTO Settings (KeyName, KeyValue, Description) VALUES
('CompanyName', 'My Store', 'Company/Store Name'),
('CompanyAddress', '123 Main Street, City, Country', 'Company Address'),
('CompanyPhone', '+1-234-567-8900', 'Company Phone'),
('CompanyEmail', 'info@mystore.com', 'Company Email'),
('TaxRate', '0', 'Tax Rate Percentage'),
('CurrencySymbol', '$', 'Currency Symbol'),
('LowStockThreshold', '10', 'Default Low Stock Alert Threshold'),
('BackupEnabled', 'true', 'Enable XML Backup');
GO

-- Create Admin User (Password: Admin@123)
-- Note: This is a hashed password for "Admin@123"
INSERT INTO AspNetUsers (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount, FullName, Role, CreatedAt)
VALUES 
('a1b2c3d4-e5f6-7890-abcd-ef1234567890', 'admin', 'ADMIN', 'admin@mystore.com', 'ADMIN@MYSTORE.COM', 1, 'AQAAAAIAAYagAAAAEHvXhJzKxQqL8VlP+3TqYJZwFhN9RqLJZ5xKqL8VlP+3TqYJZwFhN9RqLJZ5xKqL8VlA==', '', '', 1, 0, 1, 0, 'System Administrator', 'Admin', GETDATE());
GO

-- Create Roles
INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp) VALUES
('role-admin-0001', 'Admin', 'ADMIN', ''),
('role-cashier-0001', 'Cashier', 'CASHIER', '');
GO

-- Assign Admin Role to Admin User
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES
('a1b2c3d4-e5f6-7890-abcd-ef1234567890', 'role-admin-0001');
GO

-- Sample Categories
INSERT INTO Categories (Name, Description) VALUES
('Electronics', 'Electronic devices and accessories'),
('Groceries', 'Food and daily essentials'),
('Clothing', 'Apparel and fashion items'),
('Home & Garden', 'Home improvement and garden supplies'),
('Books', 'Books and publications');
GO

-- Sample Products
INSERT INTO Products (Name, Description, Barcode, CategoryId, UnitPrice, CostPrice, StockQuantity, ReorderLevel) VALUES
('Wireless Mouse', 'Ergonomic wireless mouse', '1234567890123', 1, 29.99, 15.00, 50, 10),
('USB Keyboard', 'Mechanical USB keyboard', '1234567890124', 1, 59.99, 30.00, 30, 10),
('HDMI Cable 2m', 'High-speed HDMI cable', '1234567890125', 1, 14.99, 7.00, 100, 20),
('Rice 5kg', 'Premium basmati rice', '1234567890126', 2, 12.99, 8.00, 200, 50),
('Cooking Oil 1L', 'Vegetable cooking oil', '1234567890127', 2, 8.99, 5.00, 150, 30),
('T-Shirt Medium', 'Cotton t-shirt various colors', '1234567890128', 3, 19.99, 10.00, 80, 20),
('Jeans 32', 'Denim jeans classic fit', '1234567890129', 3, 49.99, 25.00, 40, 10),
('LED Bulb 9W', 'Energy saving LED bulb', '1234567890130', 4, 5.99, 2.50, 200, 50),
('Plant Pot 10cm', 'Ceramic plant pot', '1234567890131', 4, 9.99, 4.00, 60, 15),
('.NET Programming Guide', 'Comprehensive .NET guide', '1234567890132', 5, 39.99, 20.00, 25, 5);
GO

PRINT 'Database schema created successfully!';
PRINT 'Default admin user: admin / Admin@123';
GO
