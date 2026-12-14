using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace XHS.service.PurchaseOrder
{
    public sealed class PurchaseOrderConfigLoader
    {
        public PurchaseOrderLayoutConfig Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("采购订单解析配置路径不能为空。", nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("找不到采购订单解析配置文件。", filePath);
            }

            string json = File.ReadAllText(filePath);
            PurchaseOrderLayoutConfig config;
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                config = (PurchaseOrderLayoutConfig)new DataContractJsonSerializer(typeof(PurchaseOrderLayoutConfig))
                    .ReadObject(stream);
            }
            Validate(config);
            return config;
        }

        private static void Validate(PurchaseOrderLayoutConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.ItemRowPattern))
            {
                throw new InvalidDataException("采购订单解析配置缺少 ItemRowPattern。 ");
            }

            if (config.Description == null || config.DeliveryQuantity == null || config.PackageQuantity == null)
            {
                throw new InvalidDataException("采购订单解析配置缺少必要的列坐标。 ");
            }
        }
    }
}
