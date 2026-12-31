namespace XHS.Model
{
    /// <summary>
    /// 零件属性信息。
    /// </summary>
    public class PartAttributeInfo
    {
        public int? PartAttributeId { get; set; }

        public int? PartMasterId { get; set; }

        public string AttributeCode { get; set; }

        public string AttributeValue { get; set; }
    }
}
