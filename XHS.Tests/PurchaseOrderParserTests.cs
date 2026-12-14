using System;
using System.IO;
using System.Linq;
using XHS.service.PurchaseOrder;
using XHS.Model;

namespace XHS.Tests
{
    internal static class PurchaseOrderParserTests
    {
        public static void Run()
        {
            string filePath = FindSamplePdf();
            if (!File.Exists(filePath))
            {
                Console.WriteLine("PurchaseOrderParserTests 已跳过：未找到样本 PDF。");
                return;
            }

            string configPath = Path.Combine(FindRootPath(), "XHSWorkFlow", "Config", "SAIC", "PurchaseOrder.json");
            PurchaseOrderLayoutConfig config = new PurchaseOrderConfigLoader().Load(configPath);
            PurchaseOrderDocument document = new PdfDocumentReader().Read(filePath, config.LineTolerance);
            AssertEqual(2, document.Pages.Count, "采购订单 PDF 应包含 2 页。");
            AssertTrue(document.HasTextLayer, "采购订单 PDF 应包含可提取文字层。");

            PurchaseOrderParseResult result = new CoordinatePurchaseOrderParser(config).Parse(document);
            AssertEqual("4310428910", result.PurchaseOrder.PurchaseOrderNo, "采购订单号识别不正确。");
            AssertEqual("SEP", result.PurchaseOrder.OrderType, "订单类型识别不正确。");
            AssertEqual("1", result.PurchaseOrder.Version, "版本号识别不正确。");
            AssertEqual("5500089037", result.PurchaseOrder.AgreementNo, "框架协议号识别不正确。");
            AssertEqual("苏州金鸿顺汽车部件股份有限公司", result.PurchaseOrder.SupplierName, "供应商识别不正确。");
            AssertEqual("南京市六合区普洛斯南京六合物", result.PurchaseOrder.DockAddress, "收货地址识别不正确。");
            AssertEqual(new DateTime(2026, 12, 4, 8, 46, 36), result.PurchaseOrder.IssueDate, "发出日期识别不正确。");
            AssertEqual(new DateTime(2026, 12, 16, 8, 0, 0), result.PurchaseOrder.DeliveryDate, "交货日期识别不正确。");
            AssertEqual(9, result.PurchaseOrder.DeliveryItems.Count, "采购订单明细数量不正确。");
            string[] partNumbers = { "11588202", "11615539", "11615540", "11621155", "11621156", "11708165", "11708166", "11760853", "11760854" };
            decimal[] deliveryQuantities = { 300, 200, 200, 240, 240, 240, 240, 270, 270 };
            decimal[] packageQuantities = { 300, 100, 100, 240, 240, 24, 24, 270, 270 };
            decimal[] containerQuantities = { 1, 2, 2, 1, 1, 10, 10, 1, 1 };
            for (int index = 0; index < partNumbers.Length; index++)
            {
                PurchaseOrderItemInfo item = result.PurchaseOrder.DeliveryItems[index];
                AssertEqual(partNumbers[index], item.PartNo, "零件号识别不正确，行号=" + (index + 1));
                AssertEqual(deliveryQuantities[index], item.DeliveryQuantity, "交货数量识别不正确，行号=" + (index + 1));
                AssertEqual(packageQuantities[index], item.PackageQuantity, "包装数识别不正确，行号=" + (index + 1));
                AssertEqual(containerQuantities[index], item.ContainerQuantity, "料箱数识别不正确，行号=" + (index + 1));
            }
            Console.WriteLine("PurchaseOrderParserTests 通过。");
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!object.Equals(expected, actual))
            {
                throw new InvalidOperationException(message + " Expected: " + expected + ", Actual: " + actual);
            }
        }

        private static void AssertTrue(bool value, string message)
        {
            if (!value)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static string FindRootPath()
        {
            DirectoryInfo directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "XHS.sln")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("未找到解决方案根目录。");
        }

        private static string FindSamplePdf()
        {
            string requestedPath = @"D:\doc2025\客户\XHS\新旺达\4310428910(1).pdf";
            if (File.Exists(requestedPath))
            {
                return requestedPath;
            }

            string customerRoot = @"D:\doc2025\客户\XHS";
            return Directory.Exists(customerRoot)
                ? Directory.GetFiles(customerRoot, "4310428910(1).pdf", SearchOption.AllDirectories).FirstOrDefault()
                : null;
        }
    }
}
