# Inventory POS System

A complete **Inventory Management + Point of Sale (POS) System** built with ASP.NET Core MVC (.NET 8), SQL Server, and XML integration.

## Features

### Core Functionality
- ✅ **Authentication System** - Admin & Cashier roles with secure login
- ✅ **Product Management** - Full CRUD operations with categories and barcodes
- ✅ **POS Billing System** - Fast, optimized UI for cashiers with cart management
- ✅ **Invoice Generation** - Print-ready invoices with QR code verification
- ✅ **Daily Sales Reports** - Filterable sales reports with detailed breakdowns
- ✅ **Stock Alerts** - Low quantity warnings and reorder level notifications
- ✅ **Barcode Support** - ZXing barcode generation and scanning support
- ✅ **QR Code Support** - QRCoder integration for invoice verification
- ✅ **XML Export** - Invoice export to XML format
- ✅ **XML Backup System** - Complete database backup and restore capability

### UI/UX
- 🎨 Modern dashboard with Bootstrap 5
- 📱 Fully responsive design (mobile, tablet, desktop)
- 🧭 Sidebar navigation with role-based menu items
- ⚡ Fast billing screen optimized for quick transactions
- 🖨️ Print-friendly invoice templates

### Security
- 🔐 ASP.NET Core Identity for authentication
- 🔒 Role-based authorization (Admin/Cashier)
- 🛡️ Account lockout protection
- 🔑 Secure password hashing

## Technology Stack

| Component | Technology |
|-----------|------------|
| Framework | ASP.NET Core MVC (.NET 8) |
| Database | SQL Server |
| ORM | Entity Framework Core 8 |
| Authentication | ASP.NET Core Identity |
| UI Framework | Bootstrap 5.3 |
| Icons | Bootstrap Icons |
| Barcode | ZXing.Net |
| QR Code | QRCoder |
| XML | System.Xml.Linq |

## Project Structure

```
InventoryPOS/
├── Controllers/
│   ├── AccountController.cs      # Login, Logout, Register
│   ├── DashboardController.cs    # Dashboard statistics
│   ├── CategoriesController.cs   # Category management
│   ├── ProductsController.cs     # Product CRUD
│   ├── POSController.cs          # Point of Sale operations
│   └── ReportsController.cs      # Sales & inventory reports
├── Models/
│   └── (Entities in ApplicationDbContext.cs)
├── Views/
│   ├── Account/Login.cshtml
│   ├── Dashboard/Index.cshtml
│   ├── Categories/
│   ├── Products/
│   ├── POS/
│   │   ├── Index.cshtml         # POS terminal
│   │   └── Invoice.cshtml       # Printable invoice
│   ├── Reports/
│   │   ├── Sales.cshtml
│   │   ├── LowStock.cshtml
│   │   └── Inventory.cshtml
│   └── Shared/_Layout.cshtml
├── ViewModels/
│   └── ViewModels.cs            # All view models
├── Data/
│   ├── ApplicationDbContext.cs  # EF Core context & entities
│   └── DatabaseSchema.sql       # SQL schema script
├── Services/
│   ├── XmlService.cs            # XML export/backup
│   └── BarcodeService.cs        # Barcode & QR generation
├── wwwroot/
│   ├── css/site.css
│   ├── js/site.js
│   ├── images/
│   ├── invoices/                # Generated XML invoices
│   └── backups/                 # XML backup files
├── Program.cs                   # Application entry point
├── appsettings.json             # Configuration
└── README.md
```

## Installation & Setup

### Prerequisites
- .NET 8 SDK
- SQL Server (Express or higher)
- Visual Studio 2022 or VS Code

### Step 1: Clone/Download the Project
```bash
cd /workspace/InventoryPOS
```

### Step 2: Configure Database Connection
Edit `appsettings.json` with your SQL Server connection string:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=InventoryPOSDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### Step 3: Create Database
Option A - Run the SQL script:
```bash
sqlcmd -S localhost -i Data/DatabaseSchema.sql
```

Option B - Use EF Core migrations:
```bash
dotnet ef database update
```

### Step 4: Restore NuGet Packages
```bash
dotnet restore
```

### Step 5: Build the Project
```bash
dotnet build
```

### Step 6: Run the Application
```bash
dotnet run
```

The application will start at: `http://localhost:5000`

## Default Credentials

| Username | Password | Role |
|----------|----------|------|
| admin | Admin@123 | Administrator |

## Usage Guide

### For Administrators
1. **Login** with admin credentials
2. **Manage Products**: Add, edit, delete products with barcodes
3. **Manage Categories**: Organize products into categories
4. **View Reports**: Access sales reports, inventory status, low stock alerts
5. **Export Backup**: Create XML backups of all data

### For Cashiers
1. **Login** with cashier credentials
2. **POS Terminal**: 
   - Scan barcodes or search products
   - Add items to cart
   - Apply discounts
   - Select payment method
   - Complete sale and print invoice
3. **View Sales Reports**: Daily sales summary

### Barcode Scanning
- Connect a USB barcode scanner (acts as keyboard input)
- Scanner automatically inputs barcode in POS terminal
- Press Enter to add product to cart

### Invoice Printing
- After completing a sale, invoice opens in new window
- Click "Print Invoice" button or use Ctrl+P
- Invoice includes QR code for verification

## API Endpoints

| Endpoint | Method | Description |
|----------|--------|-------------|
| /Account/Login | GET/POST | User authentication |
| /Dashboard | GET | Dashboard statistics |
| /Products | GET | Product list |
| /Products/Create | POST | Add new product |
| /POS/AddToCart | POST | Add item to cart |
| /POS/Checkout | POST | Complete sale |
| /Reports/Sales | GET | Sales report |
| /Reports/LowStock | GET | Low stock alerts |

## Database Schema

### Main Tables
- **AspNetUsers** - User accounts (Admin/Cashier)
- **Categories** - Product categories
- **Products** - Product inventory
- **Customers** - Customer information
- **Sales** - Sale transactions
- **SaleItems** - Sale line items
- **StockHistory** - Stock movement audit
- **Settings** - Application settings

## Customization

### Company Information
Update settings in the `Settings` table:
```sql
UPDATE Settings SET KeyValue = 'Your Store Name' WHERE KeyName = 'CompanyName';
UPDATE Settings SET KeyValue = 'Your Address' WHERE KeyName = 'CompanyAddress';
UPDATE Settings SET KeyValue = 'Your Phone' WHERE KeyName = 'CompanyPhone';
```

### Tax Rate
```sql
UPDATE Settings SET KeyValue = '10' WHERE KeyName = 'TaxRate'; -- 10% tax
```

### Currency Symbol
```sql
UPDATE Settings SET KeyValue = '$' WHERE KeyName = 'CurrencySymbol';
```

## Troubleshooting

### Database Connection Error
- Verify SQL Server is running
- Check connection string in appsettings.json
- Ensure database exists

### Login Issues
- Default password: `Admin@123`
- Check user exists in AspNetUsers table
- Verify roles are assigned

### Barcode Not Working
- Ensure barcode scanner is connected
- Test scanner in Notepad first
- Focus should be on barcode input field

## Support

For issues or feature requests, please check:
- Application logs in `/logs` folder
- Browser console for JavaScript errors
- SQL Server error logs

## License

This project is provided as-is for commercial use. Modify and distribute as needed.

---

**Built with ❤️ using ASP.NET Core 8**
