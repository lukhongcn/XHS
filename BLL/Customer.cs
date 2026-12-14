using System.Collections.Generic;
using XHS.DALFactory;
using XHS.IDAL;
using XHS.Model;

namespace XHS.BLL
{
    public class Customer
    {
        private readonly ICustomer dal;

        public Customer()
        {
            dal = XHS.DALFactory.Customer.Create();
        }

        public List<CustomerInfo> GetCustomers()
        {
            return dal.GetCustomers();
        }

        public CustomerInfo GetCustomerByAbbr(string customerAbbr)
        {
            return dal.GetCustomerByAbbr(customerAbbr);
        }
    }
}
