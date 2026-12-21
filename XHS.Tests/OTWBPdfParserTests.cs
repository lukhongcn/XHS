using System;
using System.IO;
using XHS.Model;
using XHS.service.PurchaseOrder;

namespace XHS.Tests
{
    internal static class OTWBPdfParserTests
    {
        public static void Run()
        {
            string filePath = @"D:\doc2025\客户\XHS\奇瑞\OTWB零部件功能操作手册（供应商）.pdf";
            if (!File.Exists(filePath))
            {
                Console.WriteLine("OTWBPdfParserTests 已跳过：未找到 OTWB PDF。 ");
                return;
            }

            string root = FindRootPath();
            string configPath = Path.Combine(root, "XHSWorkFlow", "Config", "OTWB", "PurchaseOrder.json");
            PurchaseOrderLayoutConfig config = new PurchaseOrderConfigLoader().Load(configPath);
            PurchaseOrderDocument document = new PdfDocumentReader().Read(filePath, config.LineTolerance);
            PurchaseOrderParseResult result = new CoordinatePurchaseOrderParser(config).Parse(document);

            AssertEqual(1, document.Pages.Count, "OTWB PDF 页数不正确。 ");
            AssertEqual(true, document.HasTextLayer, "OTWB PDF 应包含可提取文字层。 ");
            AssertEqual(true, result.Success, "OTWB PDF 解析不应失败。 ");
            AssertEqual("E26112906000398801", result.PurchaseOrder.PurchaseOrderNo, "OTWB 订单号识别不正确。 ");
            AssertEqual(9, result.PurchaseOrder.DeliveryItems.Count, "OTWB 明细数量不正确。 ");
            AssertEqual("202010077AA", result.PurchaseOrder.DeliveryItems[0].PartNo, "OTWB 第一条零件号不正确。 ");
            AssertEqual("F262919420", result.PurchaseOrder.DeliveryItems[8].PartNo, "OTWB 最后一条零件号不正确。 ");
            AssertEqual(60m, result.PurchaseOrder.DeliveryItems[0].DeliveryQuantity, "OTWB 第一条需求数量不正确。 ");
            Console.WriteLine("OTWBPdfParserTests 通过。 ");
        }

        private static string FindRootPath()
        {
            DirectoryInfo directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "XHS.sln"))) return directory.FullName;
                directory = directory.Parent;
            }

            throw new InvalidOperationException("未找到解决方案根目录。 ");
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!object.Equals(expected, actual)) throw new InvalidOperationException(message + " Expected: " + expected + ", Actual: " + actual);
        }
    }
}
