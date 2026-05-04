using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryPOS.Data;
using InventoryPOS.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace InventoryPOS.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.Identity?.Name ?? "";
        
        var model = new DashboardViewModel
        {
            TotalProducts = await _context.Products.CountAsync(p => p.IsActive),
            LowStockProducts = await _context.Products.CountAsync(p => p.IsActive && p.StockQuantity <= p.ReorderLevel),
            
            TodaySales = await _context.Sales.CountAsync(s => s.SaleDate.Date == DateTime.UtcNow.Date),
            TodayRevenue = await _context.Sales
                .Where(s => s.SaleDate.Date == DateTime.UtcNow.Date)
                .SumAsync(s => s.TotalAmount),
            
            MonthSales = await _context.Sales.CountAsync(s => 
                s.SaleDate.Year == DateTime.UtcNow.Year && 
                s.SaleDate.Month == DateTime.UtcNow.Month),
            MonthRevenue = await _context.Sales
                .Where(s => s.SaleDate.Year == DateTime.UtcNow.Year && 
                           s.SaleDate.Month == DateTime.UtcNow.Month)
                .SumAsync(s => s.TotalAmount),
            
            LowStockItems = await _context.Products
                .Where(p => p.IsActive && p.StockQuantity <= p.ReorderLevel)
                .Take(10)
                .ToListAsync(),
            
            RecentSales = await _context.Sales
                .Include(s => s.Customer)
                .OrderByDescending(s => s.SaleDate)
                .Take(10)
                .ToListAsync()
        };

        return View(model);
    }
}
