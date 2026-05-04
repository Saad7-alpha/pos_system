using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryPOS.Data;
using InventoryPOS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using InventoryPOS.Services;

namespace InventoryPOS.Controllers;

[Authorize]
public class POSController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IXmlService _xmlService;

    public POSController(ApplicationDbContext context, IXmlService xmlService)
    {
        _context = context;
        _xmlService = xmlService;
    }

    // GET: POS - Main billing screen
    public async Task<IActionResult> Index()
    {
        var products = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity > 0)
            .OrderBy(p => p.Name)
            .ToListAsync();

        var categories = await _context.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var customers = await _context.Customers
            .OrderBy(c => c.Name)
            .ToListAsync();

        ViewBag.Categories = categories;
        ViewBag.Customers = customers;
        
        // Get settings
        var settings = await _context.Settings.ToListAsync();
        ViewBag.CompanyName = settings.FirstOrDefault(s => s.KeyName == "CompanyName")?.KeyValue ?? "My Store";
        ViewBag.TaxRate = decimal.Parse(settings.FirstOrDefault(s => s.KeyName == "TaxRate")?.KeyValue ?? "0");
        ViewBag.CurrencySymbol = settings.FirstOrDefault(s => s.KeyName == "CurrencySymbol")?.KeyValue ?? "$";

        return View(products);
    }

    // POST: POS/AddToCart
    [HttpPost]
    public IActionResult AddToCart(int productId, int quantity = 1)
    {
        var cart = GetCartFromSession();
        
        var product = _context.Products
            .FirstOrDefault(p => p.Id == productId && p.IsActive);

        if (product == null)
            return Json(new { success = false, message = "Product not found" });

        var existingItem = cart.CartItems.FirstOrDefault(x => x.ProductId == productId);
        
        if (existingItem != null)
        {
            if (existingItem.Quantity + quantity > product.StockQuantity)
                return Json(new { success = false, message = "Insufficient stock" });
            
            existingItem.Quantity += quantity;
        }
        else
        {
            if (quantity > product.StockQuantity)
                return Json(new { success = false, message = "Insufficient stock" });

            cart.CartItems.Add(new POSCartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Barcode = product.Barcode,
                UnitPrice = product.UnitPrice,
                Quantity = quantity,
                AvailableStock = product.StockQuantity
            });
        }

        SaveCartToSession(cart);
        return Json(new { success = true, cart = GetCartSummary(cart) });
    }

    // POST: POS/AddByBarcode
    [HttpPost]
    public IActionResult AddByBarcode(string barcode, int quantity = 1)
    {
        var product = _context.Products
            .FirstOrDefault(p => p.Barcode == barcode && p.IsActive && p.StockQuantity > 0);

        if (product == null)
            return Json(new { success = false, message = "Product not found" });

        return AddToCart(product.Id, quantity);
    }

    // POST: POS/UpdateQuantity
    [HttpPost]
    public IActionResult UpdateQuantity(int productId, int quantity)
    {
        var cart = GetCartFromSession();
        var item = cart.CartItems.FirstOrDefault(x => x.ProductId == productId);

        if (item == null)
            return Json(new { success = false, message = "Item not in cart" });

        var product = _context.Products.Find(productId);
        
        if (quantity <= 0)
        {
            cart.CartItems.Remove(item);
        }
        else if (product != null && quantity > product.StockQuantity)
        {
            return Json(new { success = false, message = "Insufficient stock" });
        }
        else
        {
            item.Quantity = quantity;
        }

        SaveCartToSession(cart);
        return Json(new { success = true, cart = GetCartSummary(cart) });
    }

    // POST: POS/RemoveFromCart
    [HttpPost]
    public IActionResult RemoveFromCart(int productId)
    {
        var cart = GetCartFromSession();
        var item = cart.CartItems.FirstOrDefault(x => x.ProductId == productId);

        if (item != null)
        {
            cart.CartItems.Remove(item);
            SaveCartToSession(cart);
        }

        return Json(new { success = true, cart = GetCartSummary(cart) });
    }

    // POST: POS/ClearCart
    [HttpPost]
    public IActionResult ClearCart()
    {
        HttpContext.Session.Remove("POSCart");
        return Json(new { success = true });
    }

    // POST: POS/Checkout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(POSSessionViewModel model)
    {
        var cart = GetCartFromSession();
        
        if (cart.CartItems.Count == 0)
            return Json(new { success = false, message = "Cart is empty" });

        var userId = User.FindSystem.Security.Claims.ClaimTypes.NameIdentifier?.Value ?? User.Identity?.Name ?? "";
        
        // Generate invoice number
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";

        // Calculate totals
        var subTotal = cart.CartItems.Sum(x => x.TotalPrice);
        var taxRate = decimal.Parse(await _context.Settings
            .Where(s => s.KeyName == "TaxRate")
            .Select(s => s.KeyValue)
            .FirstOrDefaultAsync() ?? "0");
        var taxAmount = subTotal * (taxRate / 100);
        var totalAmount = subTotal + taxAmount - cart.DiscountAmount;

        // Create sale record
        var sale = new Sale
        {
            InvoiceNumber = invoiceNumber,
            CustomerId = model.CustomerId,
            UserId = userId,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            DiscountAmount = cart.DiscountAmount,
            TotalAmount = totalAmount,
            PaymentMethod = model.PaymentMethod,
            PaymentStatus = "Paid",
            SaleDate = DateTime.UtcNow,
            Notes = model.Notes
        };

        _context.Sales.Add(sale);
        await _context.SaveChangesAsync();

        // Create sale items and update stock
        foreach (var item in cart.CartItems)
        {
            var saleItem = new SaleItem
            {
                SaleId = sale.Id,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Discount = item.Discount,
                TotalPrice = item.TotalPrice
            };
            _context.SaleItems.Add(saleItem);

            // Update product stock
            var product = await _context.Products.FindAsync(item.ProductId);
            if (product != null)
            {
                product.StockQuantity -= item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;

                // Record stock history
                _context.StockHistories.Add(new StockHistory
                {
                    ProductId = product.Id,
                    QuantityChange = -item.Quantity,
                    Reason = "Sale",
                    ReferenceId = sale.Id,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await _context.SaveChangesAsync();

        // Export invoice to XML
        var companyInfo = await GetCompanyInfo();
        var saleItems = await _context.SaleItems
            .Include(si => si.Product)
            .Where(si => si.SaleId == sale.Id)
            .ToListAsync();
        
        var xmlPath = _xmlService.ExportInvoiceToXml(sale, saleItems, companyInfo);
        sale.XmlInvoicePath = xmlPath;
        await _context.SaveChangesAsync();

        // Clear cart
        HttpContext.Session.Remove("POSCart");

        return Json(new { 
            success = true, 
            invoiceNumber = invoiceNumber,
            redirectUrl = Url.Action("Invoice", "POS", new { id = sale.Id })
        });
    }

    // GET: POS/Invoice/5
    public async Task<IActionResult> Invoice(int? id)
    {
        if (id == null) return NotFound();

        var sale = await _context.Sales
            .Include(s => s.Customer)
            .Include(s => s.User)
            .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sale == null) return NotFound();

        var companyInfo = await GetCompanyInfo();
        ViewBag.CompanyInfo = companyInfo;
        ViewBag.CurrencySymbol = await _context.Settings
            .Where(s => s.KeyName == "CurrencySymbol")
            .Select(s => s.KeyValue)
            .FirstOrDefaultAsync() ?? "$";

        return View(sale);
    }

    // GET: POS/GetCart
    [HttpGet]
    public IActionResult GetCart()
    {
        var cart = GetCartFromSession();
        return Json(GetCartSummary(cart));
    }

    private POSSessionViewModel GetCartFromSession()
    {
        var cartJson = HttpContext.Session.GetString("POSCart");
        return string.IsNullOrEmpty(cartJson) ? new POSSessionViewModel() : 
            System.Text.Json.JsonSerializer.Deserialize<POSSessionViewModel>(cartJson) ?? new POSSessionViewModel();
    }

    private void SaveCartToSession(POSSessionViewModel cart)
    {
        var cartJson = System.Text.Json.JsonSerializer.Serialize(cart);
        HttpContext.Session.SetString("POSCart", cartJson);
    }

    private object GetCartSummary(POSSessionViewModel cart)
    {
        return new
        {
            items = cart.CartItems,
            itemCount = cart.CartItems.Count,
            subTotal = cart.SubTotal,
            taxAmount = cart.TaxAmount,
            discountAmount = cart.DiscountAmount,
            totalAmount = cart.TotalAmount
        };
    }

    private async Task<string> GetCompanyInfo()
    {
        var settings = await _context.Settings.ToListAsync();
        var companyName = settings.FirstOrDefault(s => s.KeyName == "CompanyName")?.KeyValue ?? "My Store";
        var companyAddress = settings.FirstOrDefault(s => s.KeyName == "CompanyAddress")?.KeyValue ?? "";
        var companyPhone = settings.FirstOrDefault(s => s.KeyName == "CompanyPhone")?.KeyValue ?? "";
        var companyEmail = settings.FirstOrDefault(s => s.KeyName == "CompanyEmail")?.KeyValue ?? "";

        return $"{companyName}\n{companyAddress}\nPhone: {companyPhone}\nEmail: {companyEmail}";
    }
}
