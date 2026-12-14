using System.Collections.Generic;
using System.Linq;

namespace XHS.service.PurchaseOrder
{
    public sealed class PurchaseOrderDocument
    {
        public PurchaseOrderDocument(string filePath, IReadOnlyList<PdfPageText> pages)
        {
            FilePath = filePath;
            Pages = pages;
        }

        public string FilePath { get; private set; }
        public IReadOnlyList<PdfPageText> Pages { get; private set; }
        public bool HasTextLayer { get { return Pages != null && Pages.Any(page => page.Elements.Count > 0); } }
    }
}
