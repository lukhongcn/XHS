using System.Collections.Generic;
using System.Runtime.Serialization;

namespace XHS.service.PurchaseOrder
{
    [DataContract]
    public sealed class PurchaseOrderLayoutConfig
    {
        [DataMember] public string CustomerAbbr { get; set; }
        [DataMember] public string ParserName { get; set; }
        [DataMember] public string ParserVersion { get; set; }
        [DataMember] public List<string> DetectionTokens { get; set; }
        [DataMember] public string ItemRowMode { get; set; }
        [DataMember] public int LeadingContinuationLines { get; set; }
        [DataMember] public string PurchaseOrderNumberPattern { get; set; }
        [DataMember] public string OrderTypePattern { get; set; }
        [DataMember] public string ItemRowPattern { get; set; }
        [DataMember] public string SupplierPattern { get; set; }
        [DataMember] public string VersionPattern { get; set; }
        [DataMember] public string AgreementPattern { get; set; }
        [DataMember] public string DockAddressLabel { get; set; }
        [DataMember] public string CompactDatePattern { get; set; }
        [DataMember] public double LineTolerance { get; set; }
        [DataMember] public double DescriptionSearchRange { get; set; }
        [DataMember] public PurchaseOrderColumnConfig Description { get; set; }
        [DataMember] public PurchaseOrderColumnConfig DeliveryQuantity { get; set; }
        [DataMember] public PurchaseOrderColumnConfig ReceivedQuantity { get; set; }
        [DataMember] public PurchaseOrderColumnConfig Unit { get; set; }
        [DataMember] public PurchaseOrderColumnConfig PackageQuantity { get; set; }
        [DataMember] public PurchaseOrderColumnConfig ContainerQuantity { get; set; }
        [DataMember] public PurchaseOrderColumnConfig DockAddress { get; set; }
    }

    [DataContract]
    public sealed class PurchaseOrderColumnConfig
    {
        [DataMember] public double MinX { get; set; }
        [DataMember] public double MaxX { get; set; }
    }
}
