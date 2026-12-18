using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using XHS.Model;

namespace XHS.service.PurchaseOrder
{
    public sealed class XlsPurchaseOrderParser
    {
        private readonly PurchaseOrderExcelLayoutConfig config;

        public XlsPurchaseOrderParser(PurchaseOrderExcelLayoutConfig config) { this.config = config ?? throw new ArgumentNullException(nameof(config)); }
        public string ParserName { get { return config.ParserName; } }
        public string ParserVersion { get { return config.ParserVersion; } }

        public bool CanParse(PurchaseOrderExcelDocument document)
        {
            string text = string.Join("\n", document.Rows.SelectMany(row => row ?? Enumerable.Empty<ExcelCellValue>()).Where(cell => cell != null).Select(cell => cell.Text));
            return config.DetectionTokens == null || config.DetectionTokens.Count == 0 || config.DetectionTokens.Any(token => text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public PurchaseOrderParseResult Parse(PurchaseOrderExcelDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            PurchaseOrderParseResult result = new PurchaseOrderParseResult
            {
                CustomerAbbr = config.CustomerAbbr, ParserName = ParserName, ParserVersion = ParserVersion,
                PageCount = 1, HasTextLayer = document.HasCells, SourceFileName = Path.GetFileName(document.FilePath), SourceFileHash = ComputeSha256(document.FilePath)
            };
            result.PurchaseOrder.PurchaseOrderNo = ReadText(document, config.PurchaseOrderNumber);
            result.PurchaseOrder.OrderType = ReadText(document, config.OrderType);
            result.PurchaseOrder.Version = ReadText(document, config.Version);
            result.PurchaseOrder.AgreementNo = ReadText(document, config.AgreementNo);
            result.PurchaseOrder.SupplierName = ReadText(document, config.SupplierName);
            result.PurchaseOrder.SupplierAddress = ReadText(document, config.SupplierAddress);
            result.PurchaseOrder.SupplierTelephone = ReadText(document, config.SupplierTelephone);
            result.PurchaseOrder.DockNo = ReadText(document, config.DockNo);
            result.PurchaseOrder.DockName = ReadText(document, config.DockName);
            result.PurchaseOrder.DockAddress = ReadText(document, config.DockAddress);
            result.PurchaseOrder.DockContact = ReadText(document, config.DockContact);
            result.PurchaseOrder.IssueDate = ReadDate(document, config.IssueDate);
            result.PurchaseOrder.DeliveryDate = ReadDate(document, config.DeliveryDate);

            ExcelItemMapping map = config.Items;
            int end = map.EndRow > 0 ? Math.Min(map.EndRow, document.Rows.Count - 1) : document.Rows.Count - 1;
            for (int rowIndex = map.StartRow; rowIndex <= end; rowIndex++)
            {
                string partNo = ReadText(document, rowIndex, map.PartNoColumn);
                if (string.IsNullOrWhiteSpace(partNo) && IsBlank(document, rowIndex, map.EndWhenBlankColumn >= 0 ? map.EndWhenBlankColumn : map.PartNoColumn)) break;
                if (string.IsNullOrWhiteSpace(partNo)) continue;
                PurchaseOrderItemInfo item = new PurchaseOrderItemInfo
                {
                    LineNo = ReadText(document, rowIndex, map.LineNoColumn), PartNo = partNo,
                    PartDescription = ReadText(document, rowIndex, map.PartDescriptionColumn),
                    RequiredDate = ReadDate(document, rowIndex, map.RequiredDateColumn),
                    DeliveryQuantity = ReadDecimal(document, rowIndex, map.DeliveryQuantityColumn),
                    ReceivedQuantity = ReadDecimal(document, rowIndex, map.ReceivedQuantityColumn),
                    Unit = ReadText(document, rowIndex, map.UnitColumn),
                    PackageQuantity = ReadDecimal(document, rowIndex, map.PackageQuantityColumn),
                    ContainerQuantity = ReadDecimal(document, rowIndex, map.ContainerQuantityColumn),
                    ContainerNo = ReadText(document, rowIndex, map.ContainerNoColumn),
                    Remark = ReadText(document, rowIndex, map.RemarkColumn),
                    RawText = string.Join("|", document.Rows[rowIndex].Select(cell => cell == null ? string.Empty : cell.Text))
                };
                result.PurchaseOrder.DeliveryItems.Add(item);
            }
            if (!document.HasCells) result.Warnings.Add("Excel文件不包含可读取的单元格。 ");
            if (string.IsNullOrWhiteSpace(result.PurchaseOrder.PurchaseOrderNo)) result.Warnings.Add("未识别到采购订单号。 ");
            if (result.PurchaseOrder.DeliveryItems.Count == 0) result.Warnings.Add("未识别到物料明细。 ");
            result.Success = result.Warnings.Count == 0;
            return result;
        }

        private static string ReadText(PurchaseOrderExcelDocument document, ExcelCellMapping mapping) { return mapping == null ? null : ReadText(document, mapping.Row + mapping.RowOffset, mapping.Column); }
        private static string ReadText(PurchaseOrderExcelDocument document, int row, int column)
        {
            if (row < 0 || row >= document.Rows.Count || column < 0 || column >= document.Rows[row].Count) return null;
            return (document.Rows[row][column] == null ? string.Empty : document.Rows[row][column].Text ?? string.Empty).Trim();
        }
        private static DateTime? ReadDate(PurchaseOrderExcelDocument document, ExcelCellMapping mapping)
        {
            if (mapping == null) return null;
            if (mapping.Row + mapping.RowOffset >= 0 && mapping.Row + mapping.RowOffset < document.Rows.Count && mapping.Column >= 0 && mapping.Column < document.Rows[mapping.Row + mapping.RowOffset].Count && document.Rows[mapping.Row + mapping.RowOffset][mapping.Column].DateValue.HasValue) return document.Rows[mapping.Row + mapping.RowOffset][mapping.Column].DateValue.Value;
            DateTime value; return DateTime.TryParse(ReadText(document, mapping), out value) ? value : (DateTime?)null;
        }
        private static DateTime? ReadDate(PurchaseOrderExcelDocument document, int row, int column) { if (column < 0) return null; DateTime value; return DateTime.TryParse(ReadText(document, row, column), out value) ? value : (DateTime?)null; }
        private static decimal? ReadDecimal(PurchaseOrderExcelDocument document, int row, int column) { if (column < 0) return null; decimal value; return decimal.TryParse(ReadText(document, row, column), NumberStyles.Any, CultureInfo.InvariantCulture, out value) ? value : (decimal?)null; }
        private static bool IsBlank(PurchaseOrderExcelDocument document, int row, int column) { return string.IsNullOrWhiteSpace(ReadText(document, row, column)); }
        private static string ComputeSha256(string filePath) { using (SHA256 sha = SHA256.Create()) using (FileStream stream = File.OpenRead(filePath)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant(); }
    }
}
