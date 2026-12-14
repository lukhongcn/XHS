using XHS.IDAL;

namespace XHS.DALFactory
{
    public class PurchaseOrder
    {
        public static IPurchaseOrder Create()
        {
            return new XHS.MSSQL.PurchaseOrder();
        }
    }
}
