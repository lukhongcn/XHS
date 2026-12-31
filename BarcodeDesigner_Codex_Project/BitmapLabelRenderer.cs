using System;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ZXing;
using ZXing.Common;
using ZXing.Rendering;

namespace BarcodeDesigner
{
    public sealed class BitmapLabelRenderer
    {
        public Bitmap Render(DataRow row, BarcodePrintRule rule)
        {
            int width = ToPixels(rule.LabelWidthMm, rule.Dpi);
            int height = ToPixels(rule.LabelHeightMm, rule.Dpi);
            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            bitmap.SetResolution(rule.Dpi, rule.Dpi);

            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush background = new SolidBrush(Color.White))
            {
                graphics.FillRectangle(background, 0, 0, width, height);
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                foreach (BarcodeBitmapElement element in rule.BitmapElements)
                {
                    DrawElement(graphics, row, rule, element);
                }
            }

            return bitmap;
        }

        private static void DrawElement(
            Graphics graphics,
            DataRow row,
            BarcodePrintRule rule,
            BarcodeBitmapElement element)
        {
            string value = ResolveValue(row, rule, element.ValueName);
            Rectangle rectangle = new Rectangle(
                ToPixels(element.X, rule.Dpi),
                ToPixels(element.Y, rule.Dpi),
                ToPixels(element.Width, rule.Dpi),
                ToPixels(element.Height, rule.Dpi));
            string type = element.Type.Trim();

            if (string.Equals(type, "Text", StringComparison.OrdinalIgnoreCase))
            {
                FontStyle style = element.Bold ? FontStyle.Bold : FontStyle.Regular;
                using (Font font = new Font(
                    string.IsNullOrWhiteSpace(element.FontName) ? "Arial" : element.FontName,
                    element.FontSize > 0 ? element.FontSize : 9,
                    style,
                    GraphicsUnit.Point))
                using (Brush brush = new SolidBrush(Color.Black))
                using (StringFormat format = CreateStringFormat(element.Alignment))
                {
                    graphics.DrawString(value, font, brush, rectangle, format);
                }
                return;
            }

            BarcodeFormat formatType = string.Equals(type, "QRCode", StringComparison.OrdinalIgnoreCase)
                ? BarcodeFormat.QR_CODE
                : BarcodeFormat.CODE_128;
            using (Bitmap barcode = CreateBarcode(value, formatType, rectangle.Width, rectangle.Height))
            {
                graphics.DrawImage(barcode, rectangle);
            }
        }

        private static Bitmap CreateBarcode(string value, BarcodeFormat format, int width, int height)
        {
            BarcodeWriterPixelData writer = new BarcodeWriterPixelData
            {
                Format = format,
                Options = new EncodingOptions
                {
                    Width = Math.Max(1, width),
                    Height = Math.Max(1, height),
                    Margin = 0,
                    PureBarcode = true
                }
            };
            PixelData pixels = writer.Write(string.IsNullOrWhiteSpace(value) ? "EMPTY" : value);
            Bitmap bitmap = new Bitmap(pixels.Width, pixels.Height, PixelFormat.Format32bppRgb);
            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, pixels.Width, pixels.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppRgb);
            try
            {
                Marshal.Copy(pixels.Pixels, 0, data.Scan0, pixels.Pixels.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        private static string ResolveValue(DataRow row, BarcodePrintRule rule, string valueName)
        {
            foreach (BarcodePrintValueRule valueRule in rule.Values)
            {
                if (string.Equals(valueRule.Name, valueName, StringComparison.OrdinalIgnoreCase))
                {
                    return BarcodePrintValueResolver.Resolve(row, valueRule);
                }
            }
            throw new InvalidOperationException("Bitmap 打印规则找不到 Values：" + valueName);
        }

        private static StringFormat CreateStringFormat(string alignment)
        {
            StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };
            if (string.Equals(alignment, "Center", StringComparison.OrdinalIgnoreCase))
            {
                format.Alignment = StringAlignment.Center;
            }
            else if (string.Equals(alignment, "Far", StringComparison.OrdinalIgnoreCase))
            {
                format.Alignment = StringAlignment.Far;
            }
            return format;
        }

        private static int ToPixels(float millimeters, int dpi)
        {
            return Math.Max(1, (int)Math.Round(millimeters * dpi / 25.4));
        }
    }
}
