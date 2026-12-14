using XHS.IDAL;

namespace XHS.DALFactory
{
    public class Customer
    {
        public static ICustomer Create()
        {
            return new XHS.MSSQL.Customer();
        }
    }
}
