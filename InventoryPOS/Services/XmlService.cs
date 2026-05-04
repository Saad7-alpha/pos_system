using System.Xml.Linq;
using InventoryPOS.Data;

namespace InventoryPOS.Services;

public interface IXmlService
{
    string ExportInvoiceToXml(Sale sale, List<SaleItem> items, string companyInfo);
    string CreateBackup(IEnumerable<Product> products, IEnumerable<Category> categories, IEnumerable<Sale> sales);
    bool RestoreFromXml(string xmlPath);
}

public class XmlService : IXmlService
{
    private readonly IWebHostEnvironment _environment;

    public XmlService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public string ExportInvoiceToXml(Sale sale, List<SaleItem> items, string companyInfo)
    {
        var xmlPath = Path.Combine(_environment.WebRootPath, "invoices", $"{sale.InvoiceNumber}.xml");
        
        // Ensure directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(xmlPath)!);

        var invoiceXml = new XElement("Invoice",
            new XAttribute("GeneratedDate", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss")),
            new XElement("CompanyInfo", companyInfo),
            new XElement("InvoiceDetails",
                new XElement("InvoiceNumber", sale.InvoiceNumber),
                new XElement("SaleDate", sale.SaleDate.ToString("yyyy-MM-dd HH:mm:ss")),
                new XElement("PaymentMethod", sale.PaymentMethod),
                new XElement("PaymentStatus", sale.PaymentStatus)
            ),
            new XElement("Customer",
                sale.CustomerId.HasValue ? 
                    new XElement("CustomerId", sale.CustomerId.Value) : 
                    new XElement("CustomerType", "Walk-in")
            ),
            new XElement("Items",
                items.Select(item => new XElement("Item",
                    new XElement("ProductId", item.ProductId),
                    new XElement("ProductName", item.Product?.Name ?? "Unknown"),
                    new XElement("Barcode", item.Product?.Barcode ?? "N/A"),
                    new XElement("Quantity", item.Quantity),
                    new XElement("UnitPrice", item.UnitPrice.ToString("F2")),
                    new XElement("Discount", item.Discount.ToString("F2")),
                    new XElement("TotalPrice", item.TotalPrice.ToString("F2"))
                ))
            ),
            new XElement("Totals",
                new XElement("SubTotal", sale.SubTotal.ToString("F2")),
                new XElement("TaxAmount", sale.TaxAmount.ToString("F2")),
                new XElement("DiscountAmount", sale.DiscountAmount.ToString("F2")),
                new XElement("TotalAmount", sale.TotalAmount.ToString("F2"))
            ),
            !string.IsNullOrEmpty(sale.Notes) ? new XElement("Notes", sale.Notes) : null
        );

        invoiceXml.Save(xmlPath);
        return xmlPath;
    }

    public string CreateBackup(IEnumerable<Product> products, IEnumerable<Category> categories, IEnumerable<Sale> sales)
    {
        var backupPath = Path.Combine(_environment.WebRootPath, "backups", $"backup_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xml");
        
        Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);

        var backupXml = new XElement("Backup",
            new XAttribute("CreatedDate", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss")),
            new XAttribute("Version", "1.0"),
            
            new XElement("Categories",
                categories.Select(c => new XElement("Category",
                    new XAttribute("Id", c.Id),
                    new XElement("Name", c.Name),
                    new XElement("Description", c.Description ?? ""),
                    new XElement("IsActive", c.IsActive),
                    new XElement("CreatedAt", c.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss"))
                ))
            ),
            
            new XElement("Products",
                products.Select(p => new XElement("Product",
                    new XAttribute("Id", p.Id),
                    new XElement("Name", p.Name),
                    new XElement("Description", p.Description ?? ""),
                    new XElement("Barcode", p.Barcode),
                    new XElement("CategoryId", p.CategoryId),
                    new XElement("UnitPrice", p.UnitPrice.ToString("F2")),
                    new XElement("CostPrice", p.CostPrice?.ToString("F2") ?? "0.00"),
                    new XElement("StockQuantity", p.StockQuantity),
                    new XElement("ReorderLevel", p.ReorderLevel),
                    new XElement("IsActive", p.IsActive),
                    new XElement("CreatedAt", p.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss"))
                ))
            ),
            
            new XElement("Sales",
                sales.Select(s => new XElement("Sale",
                    new XAttribute("Id", s.Id),
                    new XElement("InvoiceNumber", s.InvoiceNumber),
                    new XElement("CustomerId", s.CustomerId?.ToString() ?? "null"),
                    new XElement("UserId", s.UserId),
                    new XElement("SubTotal", s.SubTotal.ToString("F2")),
                    new XElement("TaxAmount", s.TaxAmount.ToString("F2")),
                    new XElement("DiscountAmount", s.DiscountAmount.ToString("F2")),
                    new XElement("TotalAmount", s.TotalAmount.ToString("F2")),
                    new XElement("PaymentMethod", s.PaymentMethod),
                    new XElement("SaleDate", s.SaleDate.ToString("yyyy-MM-ddTHH:mm:ss")),
                    new XElement("Notes", s.Notes ?? "")
                ))
            )
        );

        backupXml.Save(backupPath);
        return backupPath;
    }

    public bool RestoreFromXml(string xmlPath)
    {
        try
        {
            if (!File.Exists(xmlPath))
                return false;

            var doc = XDocument.Load(xmlPath);
            
            // Validation and restoration logic would go here
            // This is a simplified version - in production you'd want more validation
            
            var categories = doc.Root?.Element("Categories")?.Elements("Category").ToList();
            var products = doc.Root?.Element("Products")?.Elements("Product").ToList();
            
            if (categories == null || products == null)
                return false;

            // Return success - actual implementation would restore to database
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
