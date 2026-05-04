using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryPOS.Data;
using InventoryPOS.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace InventoryPOS.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductsController(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // GET: Products
    public async Task<IActionResult> Index(string? searchTerm, int? categoryId)
    {
        var products = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrEmpty(searchTerm))
        {
            products = products.Where(p => 
                p.Name.Contains(searchTerm) || 
                p.Barcode.Contains(searchTerm));
        }

        if (categoryId.HasValue)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }

        var productList = await products.OrderByDescending(p => p.CreatedAt).ToListAsync();
        
        ViewBag.SearchTerm = searchTerm;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = new SelectList(await _context.Categories.Where(c => c.IsActive).ToListAsync(), "Id", "Name");

        return View(productList);
    }

    // GET: Products/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
        
        if (product == null) return NotFound();

        return View(product);
    }

    // GET: Products/Create
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        ViewData["CategoryId"] = new SelectList(
            await _context.Categories.Where(c => c.IsActive).ToListAsync(), 
            "Id", "Name");
        return View();
    }

    // POST: Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Id,Name,Description,Barcode,CategoryId,UnitPrice,CostPrice,StockQuantity,ReorderLevel,IsActive")] ProductViewModel model)
    {
        if (ModelState.IsValid)
        {
            var product = new Product
            {
                Name = model.Name,
                Description = model.Description,
                Barcode = model.Barcode,
                CategoryId = model.CategoryId,
                UnitPrice = model.UnitPrice,
                CostPrice = model.CostPrice,
                StockQuantity = model.StockQuantity,
                ReorderLevel = model.ReorderLevel,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            // Handle image upload
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "products");
                Directory.CreateDirectory(uploadsFolder);
                
                var uniqueFileName = $"{Guid.NewGuid()}_{model.ImageFile.FileName}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ImageFile.CopyToAsync(stream);
                }
                
                product.ImageUrl = $"/images/products/{uniqueFileName}";
            }

            _context.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["CategoryId"] = new SelectList(
            await _context.Categories.Where(c => c.IsActive).ToListAsync(), 
            "Id", "Name", model.CategoryId);
        
        return View(model);
    }

    // GET: Products/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.Products.FindAsync(id);
        if (product == null) return NotFound();

        var model = new ProductViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Barcode = product.Barcode,
            CategoryId = product.CategoryId,
            UnitPrice = product.UnitPrice,
            CostPrice = product.CostPrice,
            StockQuantity = product.StockQuantity,
            ReorderLevel = product.ReorderLevel,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive
        };

        ViewData["CategoryId"] = new SelectList(
            await _context.Categories.Where(c => c.IsActive).ToListAsync(), 
            "Id", "Name", product.CategoryId);
        
        return View(model);
    }

    // POST: Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Barcode,CategoryId,UnitPrice,CostPrice,StockQuantity,ReorderLevel,ImageUrl,IsActive,ImageFile")] ProductViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null) return NotFound();

                product.Name = model.Name;
                product.Description = model.Description;
                product.Barcode = model.Barcode;
                product.CategoryId = model.CategoryId;
                product.UnitPrice = model.UnitPrice;
                product.CostPrice = model.CostPrice;
                product.StockQuantity = model.StockQuantity;
                product.ReorderLevel = model.ReorderLevel;
                product.IsActive = model.IsActive;
                product.UpdatedAt = DateTime.UtcNow;

                // Handle image upload
                if (model.ImageFile != null && model.ImageFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "products");
                    Directory.CreateDirectory(uploadsFolder);
                    
                    var uniqueFileName = $"{Guid.NewGuid()}_{model.ImageFile.FileName}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(stream);
                    }
                    
                    product.ImageUrl = $"/images/products/{uniqueFileName}";
                }

                _context.Update(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(model.Id))
                    return NotFound();
                else
                    throw;
            }
            return RedirectToAction(nameof(Index));
        }

        ViewData["CategoryId"] = new SelectList(
            await _context.Categories.Where(c => c.IsActive).ToListAsync(), 
            "Id", "Name", model.CategoryId);
        
        return View(model);
    }

    // GET: Products/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
        
        if (product == null) return NotFound();

        return View(product);
    }

    // POST: Products/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product != null)
        {
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: Products/GetByBarcode
    [HttpGet]
    public async Task<IActionResult> GetByBarcode(string barcode)
    {
        var product = await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Barcode == barcode && p.IsActive);

        if (product == null)
            return Json(new { success = false, message = "Product not found" });

        return Json(new {
            success = true,
            product = new {
                product.Id,
                product.Name,
                product.Barcode,
                product.UnitPrice,
                product.StockQuantity,
                product.ReorderLevel,
                CategoryName = product.Category?.Name
            }
        });
    }

    private bool ProductExists(int id)
    {
        return _context.Products.Any(e => e.Id == id);
    }
}
