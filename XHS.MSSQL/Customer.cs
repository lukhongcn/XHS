using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Utility;
using XHS.IDAL;
using XHS.Model;

namespace XHS.MSSQL
{
    public class Customer : ICustomer
    {
        private const string SelectColumns =
            "id,customerabbr,customername,customergroup,configpath,configfilename,enabled,remark";

        public List<CustomerInfo> GetCustomers()
        {
            string querystring = "select " + SelectColumns + " from tb_customer where enabled=1 order by customerabbr";
            return _getCustomerInfo(querystring, null);
        }

        public CustomerInfo GetCustomerByAbbr(string customerAbbr)
        {
            const string querystring =
                "select " + SelectColumns + " from tb_customer where customerabbr=@customerabbr";
            SqlParameter[] pars =
            {
                new SqlParameter("@customerabbr", SqlDbType.NVarChar, 50)
                {
                    Value = (object)(customerAbbr ?? string.Empty).Trim()
                }
            };
            List<CustomerInfo> customers = _getCustomerInfo(querystring, pars);
            return customers.Count == 0 ? null : customers[0];
        }

        private List<CustomerInfo> _getCustomerInfo(string querystring, SqlParameter[] pars)
        {
            DataSet dataSet = pars == null
                ? Data.getDataSet(querystring)
                : Data.getDataSet(querystring, pars);
            DataTable dataTable = dataSet.Tables[0];
            List<CustomerInfo> customers = new List<CustomerInfo>();

            foreach (DataRow row in dataTable.Rows)
            {
                customers.Add(new CustomerInfo
                {
                    Id = row.IsNull("id") ? (int?)null : Convert.ToInt32(row["id"]),
                    CustomerAbbr = row.IsNull("customerabbr") ? null : Convert.ToString(row["customerabbr"]),
                    CustomerName = row.IsNull("customername") ? null : Convert.ToString(row["customername"]),
                    CustomerGroup = row.IsNull("customergroup") ? null : Convert.ToString(row["customergroup"]),
                    ConfigPath = row.IsNull("configpath") ? null : Convert.ToString(row["configpath"]),
                    ConfigFileName = row.IsNull("configfilename") ? null : Convert.ToString(row["configfilename"]),
                    Enabled = !row.IsNull("enabled") && Convert.ToBoolean(row["enabled"]),
                    Remark = row.IsNull("remark") ? null : Convert.ToString(row["remark"])
                });
            }

            return customers;
        }
    }
}
