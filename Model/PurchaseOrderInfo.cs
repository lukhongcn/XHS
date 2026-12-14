using System;
using System.Collections.Generic;

namespace XHS.Model
{
    public class PurchaseOrderInfo
    {
        public int? Id { get; set; }
        public string PurchaseOrderNo { get; set; }
        public string DeliveryOrderNo { get; set; }
        public string OrderType { get; set; }
        public string Version { get; set; }
        public DateTime? IssueDate { get; set; }
        public string AgreementNo { get; set; }
        public string CustomerAbbr { get; set; }
        public string CustomerName { get; set; }
        public string SupplierName { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierAddress { get; set; }
        public string SupplierTelephone { get; set; }
        public string ShipFromCode { get; set; }
        public string ShipToCode { get; set; }
        public string DockNo { get; set; }
        public string DockName { get; set; }
        public string DockAddress { get; set; }
        public string DockContact { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public List<PurchaseOrderItemInfo> DeliveryItems { get; set; }

        public PurchaseOrderInfo()
        {
            DeliveryItems = new List<PurchaseOrderItemInfo>();
        }
    }
}
