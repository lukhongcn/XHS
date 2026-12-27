using System.Collections.Generic;
using XHS.Model;

namespace XHS.IDAL
{
    public interface IPurchaseOrder
    {
        List<PurchaseOrderInfo> GetPurchaseOrders(string customerAbbr, string purchaseOrderNo);
        List<PurchaseOrderInfo> GetLatestPurchaseOrders(string customerAbbr);
        List<PurchaseOrderInfo> SearchPurchaseOrders(string customerAbbr, string purchaseOrderNo, string supplierName);
        PurchaseOrderInfo GetPurchaseOrderById(int id);
        bool Exists(string customerAbbr, string purchaseOrderNo, string version, string fileHash);
        int SavePurchaseOrder(PurchaseOrderInfo info);
    }
}
