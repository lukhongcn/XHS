using System;
using System.IO;
using XHS.Model;
using XHS.service.PurchaseOrder;

namespace XHS.Tests
{
    internal static class PurchaseOrderXlsParserTests
    {
        public static void Run()
        {
            string root = FindRootPath();
            string filePath = @"D:\doc2025\客户\XHS\光束標簽\采购订单4201194252_2026-12-14 13_06_11.xls";
            string configPath = Path.Combine(root, "XHSWorkFlow", "Config", "SAIC", "PurchaseOrderXls.json");
            if (!File.Exists(filePath) || !File.Exists(configPath)) { Console.WriteLine("PurchaseOrderXlsParserTests 已跳过：未找到样本或配置。 "); return; }
            PurchaseOrderExcelLayoutConfig config = new PurchaseOrderExcelConfigLoader().Load(configPath);
            PurchaseOrderExcelDocument document = new XlsPurchaseOrderReader().Read(filePath, config);
            PurchaseOrderParseResult result = new XlsPurchaseOrderParser(config).Parse(document);
            AssertEqual("4201194252", result.PurchaseOrder.PurchaseOrderNo, "XLS订单号识别不正确。 ");
            AssertEqual("SEP", result.PurchaseOrder.OrderType, "XLS订单类型识别不正确。 ");
            AssertEqual("苏州金鸿顺汽车部件股份有限公司", result.PurchaseOrder.SupplierName, "XLS供应商识别不正确。 ");
            AssertEqual("江苏省无锡市惠山区桃溪东路10号正创智慧新零售华东产业基地A3-1", result.PurchaseOrder.DockAddress, "XLS收货地址识别不正确。 ");
            AssertEqual(3, result.PurchaseOrder.DeliveryItems.Count, "XLS明细数量不正确。 ");
            AssertEqual("C00666530", result.PurchaseOrder.DeliveryItems[0].PartNo, "XLS第一条零件号不正确。 ");
            AssertEqual(280m, result.PurchaseOrder.DeliveryItems[0].DeliveryQuantity, "XLS第一条交货数量不正确。 ");
            AssertEqual(35m, result.PurchaseOrder.DeliveryItems[0].PackageQuantity, "XLS第一条包装数不正确。 ");
            AssertEqual(8m, result.PurchaseOrder.DeliveryItems[0].ContainerQuantity, "XLS第一条料箱数不正确。 ");
            if (!result.Success) throw new InvalidOperationException("XLS采购订单解析失败：" + string.Join(";", result.Warnings));
            Console.WriteLine("PurchaseOrderXlsParserTests 通过。 ");
        }

        private static string FindRootPath()
        {
            string path = AppDomain.CurrentDomain.BaseDirectory;
            while (!string.IsNullOrWhiteSpace(path)) { if (Directory.Exists(Path.Combine(path, "XHS.Service"))) return path; DirectoryInfo parent = Directory.GetParent(path); if (parent == null) break; path = parent.FullName; }
            return @"D:\project\XHS";
        }

        private static void AssertEqual<T>(T expected, T actual, string message) { if (!object.Equals(expected, actual)) throw new InvalidOperationException(message + "期望：" + expected + "，实际：" + actual); }
    }
}
