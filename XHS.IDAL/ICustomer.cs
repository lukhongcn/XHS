using System.Collections.Generic;
using XHS.Model;

namespace XHS.IDAL
{
    public interface ICustomer
    {
        List<CustomerInfo> GetCustomers();

        CustomerInfo GetCustomerByAbbr(string customerAbbr);
    }
}
