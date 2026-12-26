using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using XHS.Model;

namespace XHS.service.PurchaseOrder
{
    /// <summary>
    /// OTWB 供应商出货标签 PDF 解析器。当前样本为每页一个标签。
    /// 本类只负责读取和解析，不写入 tb_ShippingGoods。
    /// </summary>
    public sealed class OTWBShippingLabelPdfParser
    {
        private const string OTWBCustomerAbbr = "QR";
        private static readonly Regex DeliveryNoRegex = new Regex(@"(?<![A-Z0-9])E\d{17}(?![A-Z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex PartNoRegex = new Regex(@"(?<![A-Z0-9])(?:F\d{8,}|20\d{7}[A-Z]{2,3})(?![A-Z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex DateRegex = new Regex(@"20\d{6}\s+\d{2}:\d{2}:\d{2}", RegexOptions.Compiled);
        private static readonly Regex CardRegex = new Regex(@"\bSK(?:DKB|B)\d+\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex PackageCodeRegex = new Regex(@"\bKDCK[0-9A-Z-]+\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex LocationRegex = new Regex(@"\bKW\d+\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly PdfDocumentReader reader;

        public OTWBShippingLabelPdfParser()
        {
            reader = new PdfDocumentReader();
        }

        public OTWBShippingParseResult Parse(string filePath)
        {
            return Parse(filePath, null);
        }

        public OTWBShippingParseResult Parse(string filePath, PurchaseOrderLayoutConfig purchaseOrderConfig)
        {
            PurchaseOrderDocument document = reader.Read(filePath, 2.5);
            OTWBShippingParseResult result = new OTWBShippingParseResult
            {
                FilePath = filePath,
                PageCount = document.Pages.Count,
                HasTextLayer = document.HasTextLayer
            };

            if (!document.HasTextLayer)
            {
                result.Warnings.Add("PDF 不包含可提取的文字层。 ");
                return result;
            }

            if (purchaseOrderConfig != null && new CoordinatePurchaseOrderParser(purchaseOrderConfig).CanParse(document))
            {
                return ParsePurchaseOrderLayout(document, result, purchaseOrderConfig);
            }

            foreach (PdfPageText page in document.Pages)
            {
                string pageText = string.Join(" ", page.Lines.Select(line => line.Text));
                OTWBShippingLabelInfo label = ParsePage(page.PageNumber, pageText);
                if (label == null)
                {
                    result.Warnings.Add(string.Format("第 {0} 页未识别到零件标签。", page.PageNumber));
                    continue;
                }

                result.Labels.Add(label);
            }

            if (result.Labels.Count == 0)
            {
                result.Warnings.Add("未识别到 OTWB 出货标签明细。 ");
                return result;
            }

            OTWBShippingLabelInfo first = result.Labels[0];
            result.PurchaseOrder = new PurchaseOrderInfo
            {
                CustomerAbbr = OTWBCustomerAbbr,
                CustomerName = "奇瑞 OTWB",
                PurchaseOrderNo = first.DeliveryNo,
                DeliveryOrderNo = first.DeliveryNo,
                OrderType = "OTWB",
                Version = "1",
                SupplierName = first.SupplierName,
                SupplierCode = first.SupplierCode,
                IssueDate = first.IssueDate,
                DeliveryDate = first.RequiredDate,
                DeliveryItems = result.Labels.Select(ToPurchaseOrderItem).ToList()
            };

            if (string.IsNullOrWhiteSpace(result.PurchaseOrder.PurchaseOrderNo))
            {
                result.Warnings.Add("未识别到配送单编号。 ");
            }

            result.Success = result.Labels.Count > 0 && result.Warnings.Count == 0;
            return result;
        }

        private static OTWBShippingParseResult ParsePurchaseOrderLayout(
            PurchaseOrderDocument document,
            OTWBShippingParseResult result,
            PurchaseOrderLayoutConfig config)
        {
            PurchaseOrderParseResult parsed = new CoordinatePurchaseOrderParser(config).Parse(document);
            result.PurchaseOrder = parsed.PurchaseOrder;
            result.PurchaseOrder.CustomerAbbr = OTWBCustomerAbbr;
            result.PurchaseOrder.Version = string.IsNullOrWhiteSpace(result.PurchaseOrder.Version) ? "1" : result.PurchaseOrder.Version;
            result.Labels = parsed.PurchaseOrder.DeliveryItems.Select((item, index) => new OTWBShippingLabelInfo
            {
                PageNumber = index + 1,
                SupplierName = parsed.PurchaseOrder.SupplierName,
                PartNo = item.PartNo,
                PartChineseName = item.PartDescription,
                Quantity = item.DeliveryQuantity.HasValue ? Convert.ToInt32(item.DeliveryQuantity.Value) : (int?)null,
                DeliveryNo = parsed.PurchaseOrder.PurchaseOrderNo,
                PackageCapacity = item.PackageQuantity,
                RecommendedLocation = item.ContainerNo,
                RequiredDate = item.RequiredDate ?? parsed.PurchaseOrder.DeliveryDate,
                RawText = item.RawText
            }).ToList();
            result.Warnings.AddRange(parsed.Warnings);
            result.Success = parsed.Success && result.Labels.Count > 0;
            return result;
        }

        private static OTWBShippingLabelInfo ParsePage(int pageNumber, string pageText)
        {
            Match partMatch = PartNoRegex.Match(pageText ?? string.Empty);
            Match deliveryMatch = DeliveryNoRegex.Match(pageText ?? string.Empty);
            if (!partMatch.Success || !deliveryMatch.Success)
            {
                return null;
            }

            string text = pageText ?? string.Empty;
            string supplierCode = ExtractSupplierCode(text);
            string supplierName = ExtractSupplierName(text);
            string chineseName = ExtractChineseName(text);
            string englishName = ExtractEnglishName(text);
            DateTime? issueDate = ExtractDate(text, 0);
            DateTime? requiredDate = ExtractDate(text, 1);
            int? quantity = ExtractQuantity(text);

            return new OTWBShippingLabelInfo
            {
                PageNumber = pageNumber,
                SupplierCode = supplierCode,
                SupplierName = supplierName,
                PartNo = partMatch.Value,
                PartChineseName = chineseName,
                PartEnglishName = englishName,
                Quantity = quantity,
                DeliveryNo = deliveryMatch.Value,
                PackageCode = MatchValue(PackageCodeRegex, text),
                SupplierBoxCardNo = MatchValue(CardRegex, text),
                RecommendedLocation = MatchValue(LocationRegex, text),
                PackageCapacity = quantity,
                IssueDate = issueDate,
                RequiredDate = requiredDate,
                RawText = text
            };
        }

        private static PurchaseOrderItemInfo ToPurchaseOrderItem(OTWBShippingLabelInfo label)
        {
            return new PurchaseOrderItemInfo
            {
                LineNo = label.PageNumber.ToString(CultureInfo.InvariantCulture),
                PartNo = label.PartNo,
                PartDescription = label.PartChineseName,
                RequiredDate = label.RequiredDate,
                DeliveryQuantity = label.Quantity,
                Unit = "件",
                SupplierBoxCardNo = label.SupplierBoxCardNo,
                PackageCapacity = label.PackageCapacity,
                RecommendedLocation = label.RecommendedLocation,
                Remark = label.PackageCode,
                RawText = label.RawText
            };
        }

        private static string ExtractSupplierCode(string text)
        {
            Match match = Regex.Match(text, @"(?<code>\d{3,6})\s*达[奥敖]", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups["code"].Value : string.Empty;
        }

        private static string ExtractSupplierName(string text)
        {
            Match match = Regex.Match(text, @"达[奥敖]\s*[（(]?\s*芜湖\s*[）)]?\s*汽车制品有限公司", RegexOptions.IgnoreCase);
            return match.Success ? Regex.Replace(match.Value, @"\s+", string.Empty) : string.Empty;
        }

        private static string ExtractChineseName(string text)
        {
            int start = text.IndexOf("零件名称", StringComparison.OrdinalIgnoreCase);
            if (start < 0) return string.Empty;
            string segment = GetNameSegment(text, start);
            MatchCollection matches = Regex.Matches(segment, @"[\u4e00-\u9fff]{3,}");
            return matches.Cast<Match>().OrderByDescending(match => match.Value.Length).Select(match => match.Value).FirstOrDefault() ?? string.Empty;
        }

        private static string ExtractEnglishName(string text)
        {
            int start = text.IndexOf("零件名称", StringComparison.OrdinalIgnoreCase);
            if (start < 0) return string.Empty;
            string segment = GetNameSegment(text, start);
            Match match = Regex.Match(segment, @"(?<name>[A-Za-z][A-Za-z ]+?)(?:\s+pp\b|\s+KW\d+|\s*$)", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups["name"].Value.Trim() : string.Empty;
        }

        private static string GetNameSegment(string text, int start)
        {
            int end = text.IndexOf("随箱卡号", start, StringComparison.OrdinalIgnoreCase);
            int length = end > start ? end - start : Math.Min(180, text.Length - start);
            return text.Substring(start, Math.Max(0, length));
        }

        private static DateTime? ExtractDate(string text, int index)
        {
            MatchCollection matches = DateRegex.Matches(text);
            if (index < 0 || index >= matches.Count) return null;
            DateTime value;
            return DateTime.TryParseExact(matches[index].Value, "yyyyMMdd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out value)
                ? value
                : (DateTime?)null;
        }

        private static int? ExtractQuantity(string text)
        {
            Match match = Regex.Match(text, @"实发数量[\s\S]{0,80}?(?<quantity>\d{1,6})(?!\d)", RegexOptions.IgnoreCase);
            int value;
            return match.Success && int.TryParse(match.Groups["quantity"].Value, out value) ? value : (int?)null;
        }

        private static string MatchValue(Regex regex, string text)
        {
            Match match = regex.Match(text ?? string.Empty);
            return match.Success ? match.Value : string.Empty;
        }
    }

    public sealed class OTWBShippingParseResult
    {
        public string FilePath { get; set; }
        public int PageCount { get; set; }
        public bool HasTextLayer { get; set; }
        public bool Success { get; set; }
        public PurchaseOrderInfo PurchaseOrder { get; set; }
        public List<OTWBShippingLabelInfo> Labels { get; set; }
        public List<string> Warnings { get; private set; }

        public OTWBShippingParseResult()
        {
            Labels = new List<OTWBShippingLabelInfo>();
            Warnings = new List<string>();
        }
    }

    public sealed class OTWBShippingLabelInfo
    {
        public int PageNumber { get; set; }
        public string SupplierCode { get; set; }
        public string SupplierName { get; set; }
        public string PartNo { get; set; }
        public string PartChineseName { get; set; }
        public string PartEnglishName { get; set; }
        public int? Quantity { get; set; }
        public string DeliveryNo { get; set; }
        public string PackageCode { get; set; }
        public string SupplierBoxCardNo { get; set; }
        public string RecommendedLocation { get; set; }
        public decimal? PackageCapacity { get; set; }
        public DateTime? IssueDate { get; set; }
        public DateTime? RequiredDate { get; set; }
        public string RawText { get; set; }
    }
}
