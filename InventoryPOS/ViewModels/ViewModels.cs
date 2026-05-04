using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryPOS.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Username is required")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Username is required")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full Name is required")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required")]
    public string Role { get; set; } = "Cashier"; // Admin or Cashier
}

public class ProductViewModel
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    [Required]
    [StringLength(100)]
    public string Barcode { get; set; } = string.Empty;
    
    [Required]
    public int CategoryId { get; set; }
    
    public IEnumerable<Category>? Categories { get; set; }
    
    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal? CostPrice { get; set; }
    
    public int StockQuantity { get; set; }
    
    public int ReorderLevel { get; set; } = 10;
    
    public string? ImageUrl { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public IFormFile? ImageFile { get; set; }
}

public class CategoryViewModel
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    public bool IsActive { get; set; } = true;
}

public class POSCartItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal Discount { get; set; }
    public decimal TotalPrice => (UnitPrice * Quantity) - Discount;
    public int AvailableStock { get; set; }
}

public class POSSessionViewModel
{
    public List<POSCartItem> CartItems { get; set; } = new();
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public decimal SubTotal => CartItems.Sum(x => x.TotalPrice);
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount => SubTotal + TaxAmount - DiscountAmount;
    public string PaymentMethod { get; set; } = "Cash";
    public string? Notes { get; set; }
}

public class SaleViewModel
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string? CustomerName { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int ItemCount { get; set; }
}

public class DashboardViewModel
{
    public int TotalProducts { get; set; }
    public int LowStockProducts { get; set; }
    public int TodaySales { get; set; }
    public decimal TodayRevenue { get; set; }
    public int MonthSales { get; set; }
    public decimal MonthRevenue { get; set; }
    public List<Product>? LowStockItems { get; set; }
    public List<Sale>? RecentSales { get; set; }
}

public class SalesReportViewModel
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<SaleDetailViewModel> Sales { get; set; } = new();
    public decimal TotalSales { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalTransactions { get; set; }
}

public class SaleDetailViewModel
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string? CustomerName { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public List<SaleItemDetailViewModel> Items { get; set; } = new();
}

public class SaleItemDetailViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalPrice { get; set; }
}
