using System.Collections.Generic;
using System.Linq;

namespace XHS.service.PurchaseOrder
{
    public sealed class PdfTextLine
    {
        public PdfTextLine(IEnumerable<PdfTextElement> elements)
        {
            Elements = elements.OrderBy(item => item.X).ToList();
            Text = string.Concat(Elements.Select(item => item.Value));
            Y = Elements.Count == 0 ? 0 : Elements.Average(item => item.Y);
        }

        public IReadOnlyList<PdfTextElement> Elements { get; private set; }
        public string Text { get; private set; }
        public double Y { get; private set; }
    }
}
