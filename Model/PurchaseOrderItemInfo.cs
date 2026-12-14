using System;

namespace XHS.Model
{
    public class PurchaseOrderItemInfo
    {
        public string LineNo { get; set; }
        public string PartNo { get; set; }
        public string PartDescription { get; set; }
        public DateTime? RequiredDate { get; set; }
        public decimal? DeliveryQuantity { get; set; }
        public decimal? ReceivedQuantity { get; set; }
        public string Unit { get; set; }
        public decimal? PackageQuantity { get; set; }
        public decimal? ContainerQuantity { get; set; }
        public string ContainerNo { get; set; }
        public string SupplierBoxCardNo { get; set; }
        public decimal? ShipmentPackageQuantity { get; set; }
        public decimal? PackageCapacity { get; set; }
        public decimal? RequiredBoxQuantity { get; set; }
        public string BatchNo { get; set; }
        public string RecommendedLocation { get; set; }
        public string Remark { get; set; }
        public string RawText { get; set; }
    }
}
