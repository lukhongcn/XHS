using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Microsoft.ApplicationBlocks.Data;
using Utility;
using XHS.IDAL;
using XHS.Model;

namespace XHS.MSSQL
{
    public class PurchaseOrder : IPurchaseOrder
    {
        private const string HeaderColumns = "id,purchaseorderno,deliveryorderno,ordertype,orderversion,issuedate,agreementno,customerabbr,customername,suppliername,suppliercode,supplieraddress,suppliertelephone,shipfromcode,shiptocode,dockno,dockname,dockaddress,dockcontact,deliverydate";

        public List<PurchaseOrderInfo> GetPurchaseOrders(string customerAbbr, string purchaseOrderNo)
        {
            string querystring = "select " + HeaderColumns + " from tb_purchaseorder where (@customerabbr='' or customerabbr=@customerabbr) and (@purchaseorderno='' or purchaseorderno=@purchaseorderno) order by id desc";
            SqlParameter[] pars =
            {
                new SqlParameter("@customerabbr", SqlDbType.NVarChar, 50) { Value = (object)(customerAbbr ?? string.Empty).Trim() },
                new SqlParameter("@purchaseorderno", SqlDbType.NVarChar, 50) { Value = (object)(purchaseOrderNo ?? string.Empty).Trim() }
            };
            return _getPurchaseOrderInfo(querystring, pars);
        }

        public List<PurchaseOrderInfo> GetLatestPurchaseOrders(string customerAbbr)
        {
            string querystring = "select top 1 " + HeaderColumns + " from tb_purchaseorder where customerabbr=@customerabbr order by id desc";
            SqlParameter[] pars =
            {
                new SqlParameter("@customerabbr", SqlDbType.NVarChar, 50) { Value = (object)(customerAbbr ?? string.Empty).Trim() }
            };
            return _getPurchaseOrderInfo(querystring, pars);
        }

        public List<PurchaseOrderInfo> SearchPurchaseOrders(string customerAbbr, string purchaseOrderNo, string supplierName)
        {
            string querystring = "select " + HeaderColumns + " from tb_purchaseorder where (@customerabbr='' or customerabbr=@customerabbr) and (@purchaseorderno='' or purchaseorderno like '%' + @purchaseorderno + '%') and (@suppliername='' or suppliername like '%' + @suppliername + '%') order by id desc";
            SqlParameter[] pars =
            {
                new SqlParameter("@customerabbr", SqlDbType.NVarChar, 50) { Value = (object)(customerAbbr ?? string.Empty).Trim() },
                new SqlParameter("@purchaseorderno", SqlDbType.NVarChar, 50) { Value = (object)(purchaseOrderNo ?? string.Empty).Trim() },
                new SqlParameter("@suppliername", SqlDbType.NVarChar, 200) { Value = (object)(supplierName ?? string.Empty).Trim() }
            };
            return _getPurchaseOrderInfo(querystring, pars);
        }

        public PurchaseOrderInfo GetPurchaseOrderById(int id)
        {
            string querystring = "select " + HeaderColumns + " from tb_purchaseorder where id=@id";
            SqlParameter[] pars = { new SqlParameter("@id", SqlDbType.Int) { Value = id } };
            List<PurchaseOrderInfo> list = _getPurchaseOrderInfo(querystring, pars);
            if (list.Count == 0) return null;
            list[0].DeliveryItems = _getPurchaseOrderItems(list[0].Id.Value);
            return list[0];
        }

        public bool Exists(string customerAbbr, string purchaseOrderNo, string version, string fileHash)
        {
            const string querystring = "select count(1) from tb_purchaseorder where (customerabbr=@customerabbr and purchaseorderno=@purchaseorderno and orderversion=@orderversion) or (@filehash<>'' and filehash=@filehash)";
            SqlParameter[] pars =
            {
                new SqlParameter("@customerabbr", SqlDbType.NVarChar, 50) { Value = (object)(customerAbbr ?? string.Empty).Trim() },
                new SqlParameter("@purchaseorderno", SqlDbType.NVarChar, 50) { Value = (object)(purchaseOrderNo ?? string.Empty).Trim() },
                new SqlParameter("@orderversion", SqlDbType.NVarChar, 50) { Value = (object)(version ?? string.Empty).Trim() },
                new SqlParameter("@filehash", SqlDbType.NVarChar, 64) { Value = (object)(fileHash ?? string.Empty).Trim() }
            };
            return Convert.ToInt32(Data.getDataScalar(querystring, pars)) > 0;
        }

        public int SavePurchaseOrder(PurchaseOrderInfo info)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));
            using (SqlConnection connection = new SqlConnection(Data.WriteConnectionStr()))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        const string headerSql = "insert into tb_purchaseorder(purchaseorderno,deliveryorderno,ordertype,orderversion,issuedate,agreementno,customerabbr,customername,suppliername,suppliercode,supplieraddress,suppliertelephone,shipfromcode,shiptocode,dockno,dockname,dockaddress,dockcontact,deliverydate) values(@purchaseorderno,@deliveryorderno,@ordertype,@orderversion,@issuedate,@agreementno,@customerabbr,@customername,@suppliername,@suppliercode,@supplieraddress,@suppliertelephone,@shipfromcode,@shiptocode,@dockno,@dockname,@dockaddress,@dockcontact,@deliverydate); select cast(scope_identity() as int);";
                        int id = Convert.ToInt32(SqlHelper.ExecuteScalar(transaction, CommandType.Text, headerSql, BuildHeaderParameters(info)));
                        const string detailSql = "insert into tb_purchaseorderdetail(purchaseorderid,[lineno],partno,partdescription,requireddate,deliveryquantity,receivedquantity,unit,packagequantity,containerquantity,containerno,supplierboxcardno,shipmentpackagequantity,packagecapacity,requiredboxquantity,batchno,recommendedlocation,remark,rawtext) values(@purchaseorderid,@lineno,@partno,@partdescription,@requireddate,@deliveryquantity,@receivedquantity,@unit,@packagequantity,@containerquantity,@containerno,@supplierboxcardno,@shipmentpackagequantity,@packagecapacity,@requiredboxquantity,@batchno,@recommendedlocation,@remark,@rawtext)";
                        foreach (PurchaseOrderItemInfo item in info.DeliveryItems ?? new List<PurchaseOrderItemInfo>())
                        {
                            SqlHelper.ExecuteNonQuery(transaction, CommandType.Text, detailSql, BuildDetailParameters(id, item));
                        }
                        transaction.Commit();
                        return id;
                    }
                    catch { transaction.Rollback(); throw; }
                }
            }
        }

        private List<PurchaseOrderInfo> _getPurchaseOrderInfo(string querystring, SqlParameter[] pars)
        {
            DataSet dataSet = pars == null ? Data.getDataSet(querystring) : Data.getDataSet(querystring, pars);
            List<PurchaseOrderInfo> result = new List<PurchaseOrderInfo>();
            if (dataSet == null || dataSet.Tables.Count == 0) return result;
            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                result.Add(new PurchaseOrderInfo
                {
                    Id = row.IsNull("id") ? (int?)null : Convert.ToInt32(row["id"]), PurchaseOrderNo = Text(row, "purchaseorderno"), DeliveryOrderNo = Text(row, "deliveryorderno"), OrderType = Text(row, "ordertype"), Version = Text(row, "orderversion"), IssueDate = Date(row, "issuedate"), AgreementNo = Text(row, "agreementno"), CustomerAbbr = Text(row, "customerabbr"), CustomerName = Text(row, "customername"), SupplierName = Text(row, "suppliername"), SupplierCode = Text(row, "suppliercode"), SupplierAddress = Text(row, "supplieraddress"), SupplierTelephone = Text(row, "suppliertelephone"), ShipFromCode = Text(row, "shipfromcode"), ShipToCode = Text(row, "shiptocode"), DockNo = Text(row, "dockno"), DockName = Text(row, "dockname"), DockAddress = Text(row, "dockaddress"), DockContact = Text(row, "dockcontact"), DeliveryDate = Date(row, "deliverydate")
                });
            }
            return result;
        }

        private List<PurchaseOrderItemInfo> _getPurchaseOrderItems(int purchaseOrderId)
        {
            const string querystring = "select [lineno],partno,partdescription,requireddate,deliveryquantity,receivedquantity,unit,packagequantity,containerquantity,containerno,supplierboxcardno,shipmentpackagequantity,packagecapacity,requiredboxquantity,batchno,recommendedlocation,remark,rawtext from tb_purchaseorderdetail where purchaseorderid=@purchaseorderid order by id";
            SqlParameter[] pars = { new SqlParameter("@purchaseorderid", SqlDbType.Int) { Value = purchaseOrderId } };
            DataSet dataSet = Data.getDataSet(querystring, pars);
            List<PurchaseOrderItemInfo> result = new List<PurchaseOrderItemInfo>();
            if (dataSet == null || dataSet.Tables.Count == 0) return result;
            foreach (DataRow row in dataSet.Tables[0].Rows) result.Add(new PurchaseOrderItemInfo { LineNo = Text(row, "lineno"), PartNo = Text(row, "partno"), PartDescription = Text(row, "partdescription"), RequiredDate = Date(row, "requireddate"), DeliveryQuantity = Decimal(row, "deliveryquantity"), ReceivedQuantity = Decimal(row, "receivedquantity"), Unit = Text(row, "unit"), PackageQuantity = Decimal(row, "packagequantity"), ContainerQuantity = Decimal(row, "containerquantity"), ContainerNo = Text(row, "containerno"), SupplierBoxCardNo = Text(row, "supplierboxcardno"), ShipmentPackageQuantity = Decimal(row, "shipmentpackagequantity"), PackageCapacity = Decimal(row, "packagecapacity"), RequiredBoxQuantity = Decimal(row, "requiredboxquantity"), BatchNo = Text(row, "batchno"), RecommendedLocation = Text(row, "recommendedlocation"), Remark = Text(row, "remark"), RawText = Text(row, "rawtext") });
            return result;
        }

        private static SqlParameter[] BuildHeaderParameters(PurchaseOrderInfo info) { return new[] { P("@purchaseorderno", info.PurchaseOrderNo, 50), P("@deliveryorderno", info.DeliveryOrderNo, 100), P("@ordertype", info.OrderType, 50), P("@orderversion", info.Version, 50), P("@issuedate", info.IssueDate), P("@agreementno", info.AgreementNo, 50), P("@customerabbr", info.CustomerAbbr, 50), P("@customername", info.CustomerName, 100), P("@suppliername", info.SupplierName, 200), P("@suppliercode", info.SupplierCode, 100), P("@supplieraddress", info.SupplierAddress, 500), P("@suppliertelephone", info.SupplierTelephone, 100), P("@shipfromcode", info.ShipFromCode, 100), P("@shiptocode", info.ShipToCode, 100), P("@dockno", info.DockNo, 100), P("@dockname", info.DockName, 200), P("@dockaddress", info.DockAddress, 500), P("@dockcontact", info.DockContact, 100), P("@deliverydate", info.DeliveryDate) }; }
        private static SqlParameter[] BuildDetailParameters(int id, PurchaseOrderItemInfo i) { return new[] { P("@purchaseorderid", id), P("@lineno", i.LineNo, 30), P("@partno", i.PartNo, 100), P("@partdescription", i.PartDescription, 500), P("@requireddate", i.RequiredDate), P("@deliveryquantity", i.DeliveryQuantity), P("@receivedquantity", i.ReceivedQuantity), P("@unit", i.Unit, 30), P("@packagequantity", i.PackageQuantity), P("@containerquantity", i.ContainerQuantity), P("@containerno", i.ContainerNo, 100), P("@supplierboxcardno", i.SupplierBoxCardNo, 100), P("@shipmentpackagequantity", i.ShipmentPackageQuantity), P("@packagecapacity", i.PackageCapacity), P("@requiredboxquantity", i.RequiredBoxQuantity), P("@batchno", i.BatchNo, 100), P("@recommendedlocation", i.RecommendedLocation, 200), P("@remark", i.Remark, 1000), P("@rawtext", i.RawText, -1) }; }
        private static SqlParameter P(string name, object value, int size = 0) { SqlParameter p = size == 0 ? new SqlParameter(name, value ?? DBNull.Value) : new SqlParameter(name, SqlDbType.NVarChar, size) { Value = value ?? DBNull.Value }; return p; }
        private static string Text(DataRow row, string column) { return row.Table.Columns.Contains(column) && !row.IsNull(column) ? Convert.ToString(row[column]) : null; }
        private static DateTime? Date(DataRow row, string column) { return row.Table.Columns.Contains(column) && !row.IsNull(column) ? Convert.ToDateTime(row[column]) : (DateTime?)null; }
        private static decimal? Decimal(DataRow row, string column) { return row.Table.Columns.Contains(column) && !row.IsNull(column) ? Convert.ToDecimal(row[column]) : (decimal?)null; }
    }
}
