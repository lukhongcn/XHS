using System.Collections.Generic;

namespace XHS.Model
{
    public class PurchaseOrderParseResult
    {
        public bool Success { get; set; }
        public string CustomerAbbr { get; set; }
        public string ParserName { get; set; }
        public string ParserVersion { get; set; }
        public PurchaseOrderInfo PurchaseOrder { get; set; }
        public List<string> Warnings { get; set; }
        public List<string> UnknownTexts { get; set; }
        public Dictionary<string, decimal> FieldConfidences { get; set; }
        public string SourceFileName { get; set; }
        public string SourceFileHash { get; set; }
        public int PageCount { get; set; }
        public bool HasTextLayer { get; set; }

        public PurchaseOrderParseResult()
        {
            PurchaseOrder = new PurchaseOrderInfo();
            Warnings = new List<string>();
            UnknownTexts = new List<string>();
            FieldConfidences = new Dictionary<string, decimal>();
        }
    }
}
