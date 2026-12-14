using System;
using System.Collections.Generic;
using System.IO;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace XHS.service.PurchaseOrder
{
    public sealed class XlsPurchaseOrderReader
    {
        public PurchaseOrderExcelDocument Read(string filePath, PurchaseOrderExcelLayoutConfig config)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) throw new FileNotFoundException("找不到Excel采购订单文件。", filePath);
            if (config == null) throw new ArgumentNullException(nameof(config));
            using (FileStream stream = File.OpenRead(filePath))
            {
                HSSFWorkbook workbook = new HSSFWorkbook(stream);
                int sheetIndex = config.SheetIndex;
                if (!string.IsNullOrWhiteSpace(config.SheetName))
                {
                    for (int index = 0; index < workbook.NumberOfSheets; index++)
                    {
                        if (string.Equals(workbook.GetSheetName(index), config.SheetName, StringComparison.OrdinalIgnoreCase)) { sheetIndex = index; break; }
                    }
                }
                if (sheetIndex < 0 || sheetIndex >= workbook.NumberOfSheets) throw new InvalidDataException("Excel采购订单找不到配置的工作表。 ");
                ISheet sheet = workbook.GetSheetAt(sheetIndex);
                DataFormatter formatter = new DataFormatter();
                List<IList<ExcelCellValue>> rows = new List<IList<ExcelCellValue>>();
                for (int rowIndex = 0; rowIndex <= sheet.LastRowNum; rowIndex++)
                {
                    IRow row = sheet.GetRow(rowIndex);
                    List<ExcelCellValue> cells = new List<ExcelCellValue>();
                    int lastCell = row == null ? 0 : Math.Max((int)row.LastCellNum, 0);
                    for (int columnIndex = 0; columnIndex < lastCell; columnIndex++)
                    {
                        ICell cell = row.GetCell(columnIndex);
                        ExcelCellValue value = new ExcelCellValue { Text = cell == null ? string.Empty : formatter.FormatCellValue(cell) };
                        if (cell != null && cell.CellType == CellType.Numeric && DateUtil.IsCellDateFormatted(cell)) value.DateValue = cell.DateCellValue;
                        cells.Add(value);
                    }
                    rows.Add(cells);
                }
                return new PurchaseOrderExcelDocument(filePath, sheet.SheetName, rows);
            }
        }
    }
}
