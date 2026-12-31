using System;
using System.Data;
using System.Globalization;
using System.Text;

namespace BarcodeDesigner
{
    public static class BarcodePrintValueResolver
    {
        public static string Resolve(DataRow row, BarcodePrintValueRule valueRule)
        {
            if (row == null || valueRule == null || valueRule.Parts == null)
            {
                return string.Empty;
            }

            StringBuilder value = new StringBuilder();
            foreach (BarcodePrintValuePart part in valueRule.Parts)
            {
                if (!string.IsNullOrWhiteSpace(part.Value))
                {
                    value.Append(part.Value);
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(part.DateFormat))
                {
                    value.Append(DateTime.Today.ToString(part.DateFormat, CultureInfo.InvariantCulture));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(part.Field) || !row.Table.Columns.Contains(part.Field))
                {
                    throw new InvalidOperationException("打印规则字段不存在：" + part.Field);
                }

                string fieldValue = Convert.ToString(row[part.Field]) ?? string.Empty;
                int start = part.Start ?? 0;
                if (start > fieldValue.Length)
                {
                    throw new InvalidOperationException("打印规则字段截取位置超出范围：" + part.Field);
                }

                int length = part.Length ?? fieldValue.Length - start;
                if (start + length > fieldValue.Length)
                {
                    throw new InvalidOperationException("打印规则字段截取长度超出范围：" + part.Field);
                }

                value.Append(fieldValue.Substring(start, length));
            }

            return value.ToString();
        }
    }
}
