using System;
using System.Drawing;
using System.Drawing.Printing;

namespace BarcodeDesigner
{
    public sealed class BitmapPrinter
    {
        public void Print(Bitmap bitmap, string printerName, float widthMm, float heightMm)
        {
            if (bitmap == null)
            {
                throw new ArgumentNullException(nameof(bitmap));
            }
            if (string.IsNullOrWhiteSpace(printerName))
            {
                throw new InvalidOperationException("Bitmap 打印方式必须配置 PrinterName。");
            }

            using (PrintDocument document = new PrintDocument())
            {
                document.PrinterSettings.PrinterName = printerName;
                if (!document.PrinterSettings.IsValid)
                {
                    throw new InvalidOperationException("找不到打印机：" + printerName);
                }

                document.PrintController = new StandardPrintController();
                document.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
                document.DefaultPageSettings.PaperSize = new PaperSize(
                    "BarcodeLabel",
                    ToHundredthsOfInch(widthMm),
                    ToHundredthsOfInch(heightMm));
                document.PrintPage += (sender, args) =>
                {
                    args.Graphics.DrawImage(
                        bitmap,
                        args.MarginBounds.Left,
                        args.MarginBounds.Top,
                        args.MarginBounds.Width,
                        args.MarginBounds.Height);
                    args.HasMorePages = false;
                };
                document.Print();
            }
        }

        private static int ToHundredthsOfInch(float millimeters)
        {
            return Math.Max(1, (int)Math.Round(millimeters / 25.4 * 100));
        }
    }
}
