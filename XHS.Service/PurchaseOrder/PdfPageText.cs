using System.Collections.Generic;

namespace XHS.service.PurchaseOrder
{
    public sealed class PdfPageText
    {
        public PdfPageText(int pageNumber, double width, double height, IReadOnlyList<PdfTextElement> elements, IReadOnlyList<PdfTextLine> lines)
        {
            PageNumber = pageNumber;
            Width = width;
            Height = height;
            Elements = elements;
            Lines = lines;
        }

        public int PageNumber { get; private set; }
        public double Width { get; private set; }
        public double Height { get; private set; }
        public IReadOnlyList<PdfTextElement> Elements { get; private set; }
        public IReadOnlyList<PdfTextLine> Lines { get; private set; }
    }
}
