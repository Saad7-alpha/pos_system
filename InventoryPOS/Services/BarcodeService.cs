using QRCoder;
using System.Drawing;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace InventoryPOS.Services;

public interface IBarcodeService
{
    byte[] GenerateBarcode(string barcode);
    byte[] GenerateQRCode(string content);
}

public class BarcodeService : IBarcodeService
{
    public byte[] GenerateBarcode(string barcode)
    {
        try
        {
            var writer = new BarcodeWriter
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Width = 300,
                    Height = 100,
                    Margin = 1
                }
            };

            var bitmap = writer.Write(barcode);
            
            using var memoryStream = new MemoryStream();
            bitmap.Save(memoryStream, System.Drawing.Imaging.ImageFormat.Png);
            return memoryStream.ToArray();
        }
        catch (Exception)
        {
            // Return empty image on error
            return GeneratePlaceholderImage("Barcode Error");
        }
    }

    public byte[] GenerateQRCode(string content)
    {
        try
        {
            var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(content, ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrCodeData);
            
            return qrCode.GetGraphic(20);
        }
        catch (Exception)
        {
            return GeneratePlaceholderImage("QR Error");
        }
    }

    private byte[] GeneratePlaceholderImage(string text)
    {
        using var bitmap = new Bitmap(300, 100);
        using var graphics = Graphics.FromImage(bitmap);
        
        graphics.Clear(Color.White);
        
        using var font = new Font("Arial", 16, FontStyle.Bold);
        using var brush = new SolidBrush(Color.Red);
        
        var stringFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        
        graphics.DrawString(text, font, brush, 
            new RectangleF(0, 0, 300, 100), stringFormat);
        
        using var memoryStream = new MemoryStream();
        bitmap.Save(memoryStream, System.Drawing.Imaging.ImageFormat.Png);
        return memoryStream.ToArray();
    }
}
