using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace XHS.service.PurchaseOrder
{
    public sealed class PurchaseOrderExcelConfigLoader
    {
        public PurchaseOrderExcelLayoutConfig Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Excel采购订单配置路径不能为空。", nameof(filePath));
            if (!File.Exists(filePath)) throw new FileNotFoundException("找不到Excel采购订单解析配置文件。", filePath);
            string json = File.ReadAllText(filePath);
            PurchaseOrderExcelLayoutConfig config;
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                config = (PurchaseOrderExcelLayoutConfig)new DataContractJsonSerializer(typeof(PurchaseOrderExcelLayoutConfig)).ReadObject(stream);
            }
            Validate(config);
            return config;
        }

        private static void Validate(PurchaseOrderExcelLayoutConfig config)
        {
            if (config == null || config.PurchaseOrderNumber == null || config.Items == null)
                throw new InvalidDataException("Excel采购订单配置缺少订单号或明细布局。 ");
            if (config.Items.StartRow < 0 || config.Items.PartNoColumn < 0 || config.Items.DeliveryQuantityColumn < 0)
                throw new InvalidDataException("Excel采购订单配置的明细坐标无效。 ");
        }
    }
}
