using System.Collections.Generic;
using XHS.Model;

namespace XHS.IDAL
{
    public interface IPurchaseOrder
    {
        List<PurchaseOrderInfo> GetPurchaseOrders(string customerAbbr, string purchaseOrderNo);
        PurchaseOrderInfo GetPurchaseOrderById(int id);
        bool Exists(string customerAbbr, string purchaseOrderNo, string version, string fileHash);
        int SavePurchaseOrder(PurchaseOrderInfo info);
    }
}
