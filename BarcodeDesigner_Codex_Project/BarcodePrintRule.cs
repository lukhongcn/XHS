using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace BarcodeDesigner
{
    public sealed class BarcodePrintRule
    {
        public string TemplateFile { get; set; }
        public List<BarcodePrintValueRule> Values { get; set; }
        public string OutputType { get; set; }
        public float LabelWidthMm { get; set; }
        public float LabelHeightMm { get; set; }
        public int Dpi { get; set; }
        public List<BarcodeBitmapElement> BitmapElements { get; set; }
    }

    public sealed class BarcodePrintValueRule
    {
        public string Name { get; set; }
        public List<BarcodePrintValuePart> Parts { get; set; }
    }

    public sealed class BarcodePrintValuePart
    {
        public string Field { get; set; }
        public string Value { get; set; }
        public string DateFormat { get; set; }
        public int? Start { get; set; }
        public int? Length { get; set; }
    }

    public sealed class BarcodeBitmapElement
    {
        public string Type { get; set; }
        public string ValueName { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
        public string FontName { get; set; }
        public float FontSize { get; set; }
        public bool Bold { get; set; }
        public string Alignment { get; set; }
    }

    public static class BarcodePrintRuleLoader
    {
        public static BarcodePrintRule Load(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("找不到标签打印规则文件。", filePath);
            }

            BarcodePrintRule rule = new JavaScriptSerializer()
                .Deserialize<BarcodePrintRule>(File.ReadAllText(filePath));
            if (rule == null)
            {
                throw new InvalidDataException("标签打印规则为空：" + filePath);
            }

            bool isBitmap = string.Equals(rule.OutputType, "Bitmap", StringComparison.OrdinalIgnoreCase);
            if (!isBitmap && string.IsNullOrWhiteSpace(rule.TemplateFile))
            {
                throw new InvalidDataException("标签打印规则缺少 TemplateFile：" + filePath);
            }

            if (isBitmap && (rule.LabelWidthMm <= 0 || rule.LabelHeightMm <= 0
                || rule.Dpi <= 0 || rule.BitmapElements == null
                || rule.BitmapElements.Count == 0))
            {
                throw new InvalidDataException("Bitmap 标签打印规则缺少尺寸、DPI 或 BitmapElements：" + filePath);
            }

            if (rule.Values == null || rule.Values.Count == 0)
            {
                throw new InvalidDataException("标签打印规则缺少 Values：" + filePath);
            }

            foreach (BarcodePrintValueRule valueRule in rule.Values)
            {
                if (valueRule == null
                    || string.IsNullOrWhiteSpace(valueRule.Name)
                    || valueRule.Parts == null
                    || valueRule.Parts.Count == 0)
                {
                    throw new InvalidDataException("标签打印规则中存在无效 Values 项：" + filePath);
                }

                foreach (BarcodePrintValuePart part in valueRule.Parts)
                {
                    if (part == null
                        || (string.IsNullOrWhiteSpace(part.Field)
                            && string.IsNullOrWhiteSpace(part.Value)
                            && string.IsNullOrWhiteSpace(part.DateFormat)))
                    {
                        throw new InvalidDataException("标签打印规则中存在无效字段或固定值：" + filePath);
                    }

                    if (part.Start.HasValue && part.Start.Value < 0)
                    {
                        throw new InvalidDataException("标签打印规则 Start 不能小于 0：" + filePath);
                    }

                    if (part.Length.HasValue && part.Length.Value <= 0)
                    {
                        throw new InvalidDataException("标签打印规则 Length 必须大于 0：" + filePath);
                    }
                }
            }

            if (isBitmap)
            {
                foreach (BarcodeBitmapElement element in rule.BitmapElements)
                {
                    if (element == null
                        || string.IsNullOrWhiteSpace(element.Type)
                        || string.IsNullOrWhiteSpace(element.ValueName)
                        || element.Width <= 0
                        || element.Height <= 0
                        || element.X < 0
                        || element.Y < 0)
                    {
                        throw new InvalidDataException("Bitmap 标签打印规则中存在无效元素：" + filePath);
                    }
                }
            }

            return rule;
        }
    }
}
