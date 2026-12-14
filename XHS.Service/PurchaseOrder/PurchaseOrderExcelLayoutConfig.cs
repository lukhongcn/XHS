using System.Collections.Generic;
using System.Runtime.Serialization;

namespace XHS.service.PurchaseOrder
{
    [DataContract]
    public sealed class PurchaseOrderExcelLayoutConfig
    {
        [DataMember] public string CustomerAbbr { get; set; }
        [DataMember] public string ParserName { get; set; }
        [DataMember] public string ParserVersion { get; set; }
        [DataMember] public int SheetIndex { get; set; }
        [DataMember] public string SheetName { get; set; }
        [DataMember] public List<string> DetectionTokens { get; set; }
        [DataMember] public ExcelCellMapping PurchaseOrderNumber { get; set; }
        [DataMember] public ExcelCellMapping OrderType { get; set; }
        [DataMember] public ExcelCellMapping Version { get; set; }
        [DataMember] public ExcelCellMapping IssueDate { get; set; }
        [DataMember] public ExcelCellMapping AgreementNo { get; set; }
        [DataMember] public ExcelCellMapping SupplierName { get; set; }
        [DataMember] public ExcelCellMapping SupplierAddress { get; set; }
        [DataMember] public ExcelCellMapping SupplierTelephone { get; set; }
        [DataMember] public ExcelCellMapping DockNo { get; set; }
        [DataMember] public ExcelCellMapping DockName { get; set; }
        [DataMember] public ExcelCellMapping DockAddress { get; set; }
        [DataMember] public ExcelCellMapping DockContact { get; set; }
        [DataMember] public ExcelCellMapping DeliveryDate { get; set; }
        [DataMember] public ExcelItemMapping Items { get; set; }
    }

    [DataContract]
    public sealed class ExcelCellMapping
    {
        [DataMember] public int Row { get; set; }
        [DataMember] public int Column { get; set; }
        [DataMember] public int RowOffset { get; set; }
        [DataMember] public string DateFormat { get; set; }
    }

    [DataContract]
    public sealed class ExcelItemMapping
    {
        [DataMember] public int HeaderRow { get; set; }
        [DataMember] public int StartRow { get; set; }
        [DataMember] public int EndRow { get; set; }
        [DataMember] public int EndWhenBlankColumn { get; set; }
        [DataMember] public int LineNoColumn { get; set; }
        [DataMember] public int PartNoColumn { get; set; }
        [DataMember] public int PartDescriptionColumn { get; set; }
        [DataMember] public int RequiredDateColumn { get; set; }
        [DataMember] public int DeliveryQuantityColumn { get; set; }
        [DataMember] public int ReceivedQuantityColumn { get; set; }
        [DataMember] public int UnitColumn { get; set; }
        [DataMember] public int PackageQuantityColumn { get; set; }
        [DataMember] public int ContainerQuantityColumn { get; set; }
        [DataMember] public int ContainerNoColumn { get; set; }
        [DataMember] public int RemarkColumn { get; set; }
    }
}
