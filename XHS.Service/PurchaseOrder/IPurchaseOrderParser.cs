using XHS.Model;

namespace XHS.service.PurchaseOrder
{
    public interface IPurchaseOrderParser
    {
        string ParserName { get; }
        string ParserVersion { get; }
        bool CanParse(PurchaseOrderDocument document);
        PurchaseOrderParseResult Parse(PurchaseOrderDocument document);
    }
}
