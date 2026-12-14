using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace XHS.service.PurchaseOrder
{
    public sealed class PdfDocumentReader
    {
        private const double DefaultLineTolerance = 2.5;

        public PurchaseOrderDocument Read(string filePath)
        {
            return Read(filePath, DefaultLineTolerance);
        }

        public PurchaseOrderDocument Read(string filePath, double lineTolerance)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("PDF 文件路径不能为空。", nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("找不到 PDF 文件。", filePath);
            }

            List<PdfPageText> pages = new List<PdfPageText>();
            using (PdfDocument document = PdfDocument.Open(filePath))
            {
                int pageNumber = 0;
                foreach (Page page in document.GetPages())
                {
                    pageNumber++;
                    List<PdfTextElement> elements = page.Letters
                        .Where(letter => !string.IsNullOrEmpty(letter.Value))
                        .Select(letter => new PdfTextElement(
                            pageNumber,
                            letter.Value,
                            letter.GlyphRectangle.BottomLeft.X,
                            letter.GlyphRectangle.BottomLeft.Y,
                            letter.GlyphRectangle.Width,
                            letter.GlyphRectangle.Height,
                            letter.FontName,
                            letter.FontSize))
                        .ToList();

                    List<PdfTextLine> lines = elements
                        .GroupBy(element => FindLineBucket(element.Y, lineTolerance > 0 ? lineTolerance : DefaultLineTolerance))
                        .OrderByDescending(group => group.Average(element => element.Y))
                        .Select(group => new PdfTextLine(group))
                        .ToList();

                    pages.Add(new PdfPageText(pageNumber, page.Width, page.Height, elements, lines));
                }
            }

            return new PurchaseOrderDocument(filePath, pages);
        }

        private static double FindLineBucket(double y, double tolerance)
        {
            return Math.Round(y / tolerance) * tolerance;
        }
    }
}
