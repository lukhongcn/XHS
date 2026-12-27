using System.Collections.Generic;
using XHS.DALFactory;
using XHS.IDAL;
using XHS.Model;

namespace XHS.BLL
{
    public class PurchaseOrder
    {
        private readonly IPurchaseOrder dal;

        public PurchaseOrder()
        {
            dal = XHS.DALFactory.PurchaseOrder.Create();
        }

        public List<PurchaseOrderInfo> GetPurchaseOrders(string customerAbbr, string purchaseOrderNo)
        {
            return dal.GetPurchaseOrders(customerAbbr, purchaseOrderNo);
        }

        public List<PurchaseOrderInfo> GetLatestPurchaseOrders(string customerAbbr)
        {
            return dal.GetLatestPurchaseOrders(customerAbbr);
        }

        public List<PurchaseOrderInfo> SearchPurchaseOrders(string customerAbbr, string purchaseOrderNo, string supplierName)
        {
            return dal.SearchPurchaseOrders(customerAbbr, purchaseOrderNo, supplierName);
        }

        public PurchaseOrderInfo GetPurchaseOrderById(int id)
        {
            return dal.GetPurchaseOrderById(id);
        }

        public bool Exists(string customerAbbr, string purchaseOrderNo, string version, string fileHash)
        {
            return dal.Exists(customerAbbr, purchaseOrderNo, version, fileHash);
        }

        public int SavePurchaseOrder(PurchaseOrderInfo info)
        {
            return dal.SavePurchaseOrder(info);
        }
    }
}
