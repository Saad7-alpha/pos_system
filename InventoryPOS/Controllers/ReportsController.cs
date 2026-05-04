using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryPOS.Data;
using InventoryPOS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using InventoryPOS.Services;

namespace InventoryPOS.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IXmlService _xmlService;

    public ReportsController(ApplicationDbContext context, IXmlService xmlService)
    {
        _context = context;
        _xmlService = xmlService;
    }

    // GET: Reports/Sales
    public async Task<IActionResult> Sales(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.UtcNow.Date;
        var end = endDate ?? DateTime.UtcNow.Date.AddDays(1).AddSeconds(-1);

        var sales = await _context.Sales
            .Include(s => s.Customer)
            .Include(s => s.User)
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
            .Where(s => s.SaleDate >= start && s.SaleDate <= end)
            .OrderByDescending(s => s.SaleDate)
            .ToListAsync();

        var model = new SalesReportViewModel
        {
            StartDate = start,
            EndDate = end,
            TotalTransactions = sales.Count,
            TotalRevenue = sales.Sum(s => s.TotalAmount),
            TotalSales = sales.Count
        };

        foreach (var sale in sales)
        {
            model.Sales.Add(new SaleDetailViewModel
            {
                Id = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                SaleDate = sale.SaleDate,
                CustomerName = sale.Customer?.Name ?? "Walk-in",
                CashierName = sale.User?.FullName ?? sale.User?.UserName ?? "Unknown",
                PaymentMethod = sale.PaymentMethod,
                SubTotal = sale.SubTotal,
                TaxAmount = sale.TaxAmount,
                DiscountAmount = sale.DiscountAmount,
                TotalAmount = sale.TotalAmount,
                Items = sale.SaleItems?.Select(si => new SaleItemDetailViewModel
                {
                    ProductName = si.Product?.Name ?? "Unknown",
                    Barcode = si.Product?.Barcode ?? "N/A",
                    Quantity = si.Quantity,
                    UnitPrice = si.UnitPrice,
                    Discount = si.Discount,
                    TotalPrice = si.TotalPrice
                }).ToList() ?? new List<SaleItemDetailViewModel>()
            });
        }

        ViewBag.StartDate = start.ToString("yyyy-MM-dd");
        ViewBag.EndDate = end.ToString("yyyy-MM-dd");

        return View(model);
    }

    // GET: Reports/DailySales
    public async Task<IActionResult> DailySales(DateTime? date)
    {
        var selectedDate = date ?? DateTime.UtcNow.Date;
        var startOfDay = selectedDate.Date;
        var endOfDay = selectedDate.Date.AddDays(1).AddSeconds(-1);

        var sales = await _context.Sales
            .Include(s => s.User)
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
            .Where(s => s.SaleDate >= startOfDay && s.SaleDate <= endOfDay)
            .OrderByDescending(s => s.SaleDate)
            .ToListAsync();

        var model = new SalesReportViewModel
        {
            StartDate = startOfDay,
            EndDate = endOfDay,
            TotalTransactions = sales.Count,
            TotalRevenue = sales.Sum(s => s.TotalAmount),
            TotalSales = sales.Count
        };

        foreach (var sale in sales)
        {
            model.Sales.Add(new SaleDetailViewModel
            {
                Id = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                SaleDate = sale.SaleDate,
                CustomerName = "Walk-in",
                CashierName = sale.User?.FullName ?? sale.User?.UserName ?? "Unknown",
                PaymentMethod = sale.PaymentMethod,
                SubTotal = sale.SubTotal,
                TaxAmount = sale.TaxAmount,
                DiscountAmount = sale.DiscountAmount,
                TotalAmount = sale.TotalAmount,
                Items = sale.SaleItems?.Select(si => new SaleItemDetailViewModel
                {
                    ProductName = si.Product?.Name ?? "Unknown",
                    Barcode = si.Product?.Barcode ?? "N/A",
                    Quantity = si.Quantity,
                    UnitPrice = si.UnitPrice,
                    Discount = si.Discount,
                    TotalPrice = si.TotalPrice
                }).ToList() ?? new List<SaleItemDetailViewModel>()
            });
        }

        ViewBag.SelectedDate = selectedDate.ToString("yyyy-MM-dd");

        return View("Sales", model);
    }

    // GET: Reports/LowStock
    public async Task<IActionResult> LowStock()
    {
        var products = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity <= p.ReorderLevel)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

        return View(products);
    }

    // GET: Reports/Inventory
    public async Task<IActionResult> Inventory(int? categoryId)
    {
        var products = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (categoryId.HasValue)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }

        var productList = await products.OrderBy(p => p.Name).ToListAsync();
        
        ViewBag.Categories = new SelectList(
            await _context.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(),
            "Id", "Name", categoryId);

        return View(productList);
    }

    // POST: Reports/ExportBackup
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportBackup()
    {
        var products = await _context.Products.ToListAsync();
        var categories = await _context.Categories.ToListAsync();
        var sales = await _context.Sales.ToListAsync();

        var backupPath = _xmlService.CreateBackup(products, categories, sales);

        return Json(new { 
            success = true, 
            message = "Backup created successfully",
            path = backupPath 
        });
    }

    // GET: Reports/DownloadBackup
    [Authorize(Roles = "Admin")]
    public IActionResult DownloadBackup(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return NotFound();

        var filePath = Path.Combine(_context.GetType().Assembly.Location, "..", "..", "..", "wwwroot", "backups", fileName);
        
        if (!System.IO.File.Exists(filePath))
            return NotFound();

        var fileBytes = System.IO.File.ReadAllBytes(filePath);
        return File(fileBytes, "application/xml", fileName);
    }
}
