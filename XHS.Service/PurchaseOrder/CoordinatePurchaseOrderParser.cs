using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using XHS.Model;

namespace XHS.service.PurchaseOrder
{
    public sealed class CoordinatePurchaseOrderParser : IPurchaseOrderParser
    {
        private readonly PurchaseOrderLayoutConfig config;
        public CoordinatePurchaseOrderParser(PurchaseOrderLayoutConfig config) { this.config = config ?? throw new ArgumentNullException(nameof(config)); }
        public string ParserName { get { return config.ParserName; } }
        public string ParserVersion { get { return config.ParserVersion; } }
        public bool CanParse(PurchaseOrderDocument document)
        {
            string text = FullText(document);
            return config.DetectionTokens != null && config.DetectionTokens.Any(token => text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        public PurchaseOrderParseResult Parse(PurchaseOrderDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            string text = FullText(document);
            PurchaseOrderParseResult result = new PurchaseOrderParseResult { CustomerAbbr = config.CustomerAbbr, ParserName = ParserName, ParserVersion = ParserVersion, PageCount = document.Pages.Count, HasTextLayer = document.HasTextLayer, SourceFileName = Path.GetFileName(document.FilePath), SourceFileHash = Hash(document.FilePath) };
            Match po = Regex.Match(text, config.PurchaseOrderNumberPattern ?? @"(?<!\d)\d{10}(?!\d)");
            result.PurchaseOrder.PurchaseOrderNo = po.Success ? po.Value : null;
            result.PurchaseOrder.OrderType = Pattern(text, config.OrderTypePattern);
            result.PurchaseOrder.SupplierName = Pattern(text, config.SupplierPattern);
            result.PurchaseOrder.Version = Pattern(text, config.VersionPattern);
            result.PurchaseOrder.AgreementNo = Pattern(text, config.AgreementPattern);
            result.PurchaseOrder.DockAddress = HeaderValue(document, config.DockAddressLabel, config.DockAddress);
            List<DateTime> dates = Dates(text, config.CompactDatePattern);
            if (dates.Count > 0) result.PurchaseOrder.IssueDate = dates[0];
            if (dates.Count > 1) result.PurchaseOrder.DeliveryDate = dates[1];
            foreach (PdfPageText page in document.Pages)
            {
                if (string.Equals(config.ItemRowMode, "MultiLine", StringComparison.OrdinalIgnoreCase))
                {
                    ParseMultiLineItems(page, result.PurchaseOrder.DeliveryItems);
                }
                else
                {
                    ParseSingleLineItems(page, result.PurchaseOrder.DeliveryItems);
                }
            }
            if (string.IsNullOrWhiteSpace(result.PurchaseOrder.PurchaseOrderNo)) result.Warnings.Add("未识别到采购订单号。 ");
            if (result.PurchaseOrder.DeliveryItems.Count == 0) result.Warnings.Add("未识别到物料明细。 ");
            result.Success = result.Warnings.Count == 0;
            return result;
        }
        private static string FullText(PurchaseOrderDocument d) { return string.Join("\n", d.Pages.SelectMany(p => p.Lines).Select(l => l.Text)); }
        private void ParseSingleLineItems(PdfPageText page, IList<PurchaseOrderItemInfo> items)
        {
            foreach (PdfTextLine line in page.Lines)
            {
                Match row = Regex.Match(line.Text, config.ItemRowPattern ?? string.Empty);
                if (!row.Success) continue;
                PurchaseOrderItemInfo item = CreateItem(row, line.Text, line.Elements);
                item.PartDescription = Description(page, line, config.Description, config.DescriptionSearchRange);
                items.Add(item);
            }
        }
        private void ParseMultiLineItems(PdfPageText page, IList<PurchaseOrderItemInfo> items)
        {
            List<int> rowIndexes = page.Lines
                .Select((line, index) => new { line, index })
                .Where(item => Regex.IsMatch(item.line.Text, config.ItemRowPattern ?? string.Empty))
                .Select(item => item.index)
                .ToList();
            int leadingLines = Math.Max(0, config.LeadingContinuationLines);
            for (int index = 0; index < rowIndexes.Count; index++)
            {
                int mainIndex = rowIndexes[index];
                int start = Math.Max(0, mainIndex - leadingLines);
                int end = index + 1 < rowIndexes.Count
                    ? Math.Max(start + 1, rowIndexes[index + 1] - leadingLines)
                    : page.Lines.Count;
                List<PdfTextLine> group = page.Lines.Skip(start).Take(end - start).ToList();
                PdfTextLine mainLine = page.Lines[mainIndex];
                Match row = Regex.Match(mainLine.Text, config.ItemRowPattern ?? string.Empty);
                if (!row.Success) continue;
                List<PdfTextElement> elements = group.SelectMany(line => line.Elements).ToList();
                PurchaseOrderItemInfo item = CreateItem(row, string.Join(" ", group.Select(line => line.Text)), elements);
                item.PartDescription = Column(mainLine, config.Description);
                if (string.IsNullOrWhiteSpace(item.PartDescription))
                {
                    item.PartDescription = Description(page, mainLine, config.Description, config.DescriptionSearchRange);
                }
                items.Add(item);
            }
        }
        private PurchaseOrderItemInfo CreateItem(Match row, string rawText, IEnumerable<PdfTextElement> elements)
        {
            return new PurchaseOrderItemInfo
            {
                LineNo = Group(row, "line"),
                PartNo = Group(row, "part"),
                RawText = rawText,
                DeliveryQuantity = Decimal(Column(elements, config.DeliveryQuantity)),
                ReceivedQuantity = Decimal(Column(elements, config.ReceivedQuantity)),
                Unit = Column(elements, config.Unit),
                PackageQuantity = Decimal(Column(elements, config.PackageQuantity)),
                ContainerQuantity = Decimal(Column(elements, config.ContainerQuantity))
            };
        }
        private static string Pattern(string text, string pattern) { if (string.IsNullOrWhiteSpace(pattern)) return null; Match m = Regex.Match(text, pattern, RegexOptions.IgnoreCase); return m.Success ? (m.Groups.Count > 1 ? m.Groups[1].Value : m.Value) : null; }
        private static string Group(Match m, string name) { return m.Groups[name].Success ? m.Groups[name].Value : null; }
        private static string HeaderValue(PurchaseOrderDocument d, string label, PurchaseOrderColumnConfig c) { if (string.IsNullOrWhiteSpace(label) || c == null) return null; foreach (PdfPageText p in d.Pages) foreach (PdfTextLine l in p.Lines) if (l.Text.IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0) return Column(l, c); return null; }
        private static string Column(PdfTextLine l, PurchaseOrderColumnConfig c) { return c == null ? null : string.Concat(l.Elements.Where(e => e.X >= c.MinX && e.X < c.MaxX).OrderBy(e => e.X).Select(e => e.Value)).Trim(); }
        private static string Column(IEnumerable<PdfTextElement> elements, PurchaseOrderColumnConfig c) { return c == null ? null : string.Concat(elements.Where(e => e.X >= c.MinX && e.X < c.MaxX).OrderByDescending(e => e.Y).ThenBy(e => e.X).Select(e => e.Value)).Trim(); }
        private static string Description(PdfPageText p, PdfTextLine current, PurchaseOrderColumnConfig c, double range) { return string.Concat(p.Lines.Where(l => Math.Abs(l.Y - current.Y) < range).Select(l => Column(l, c)).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct()); }
        private static decimal? Decimal(string value) { decimal n; return decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out n) ? n : (decimal?)null; }
        private static List<DateTime> Dates(string text, string pattern) { List<DateTime> result = new List<DateTime>(); if (string.IsNullOrWhiteSpace(pattern)) return result; foreach (Match m in Regex.Matches(text, pattern)) { DateTime d; if (!DateTime.TryParseExact(m.Groups[1].Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue; if (m.Groups.Count > 2 && m.Groups[2].Success) d = d.AddHours(Convert.ToInt32(m.Groups[2].Value)).AddMinutes(Convert.ToInt32(m.Groups[3].Value)).AddSeconds(m.Groups.Count > 4 && m.Groups[4].Success ? Convert.ToInt32(m.Groups[4].Value) : 0); else { string tail = text.Substring(m.Index, Math.Min(250, text.Length - m.Index)); Match time = Regex.Match(tail, @"(?<!\d)(\d{1,2}):(\d{2}):(\d{2})(?!\d)"); if (time.Success) d = d.AddHours(Convert.ToInt32(time.Groups[1].Value)).AddMinutes(Convert.ToInt32(time.Groups[2].Value)).AddSeconds(Convert.ToInt32(time.Groups[3].Value)); } if (!result.Contains(d)) result.Add(d); } return result; }
        private static string Hash(string path) { using (SHA256 sha = SHA256.Create()) using (FileStream s = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", string.Empty).ToLowerInvariant(); }
    }
}
