using System.Collections.Generic;
using System.Linq;

namespace XHS.service.PurchaseOrder
{
    public sealed class PurchaseOrderExcelDocument
    {
        public PurchaseOrderExcelDocument(string filePath, string sheetName, IList<IList<ExcelCellValue>> rows)
        {
            FilePath = filePath;
            SheetName = sheetName;
            Rows = rows;
        }

        public string FilePath { get; private set; }
        public string SheetName { get; private set; }
        public IList<IList<ExcelCellValue>> Rows { get; private set; }
        public bool HasCells { get { return Rows != null && Rows.Any(row => row != null && row.Any(cell => cell != null && !string.IsNullOrWhiteSpace(cell.Text))); } }
    }
}
