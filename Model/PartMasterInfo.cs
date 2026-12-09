namespace XHS.Model
{
    /// <summary>
    /// 零件主数据信息，用于查询 JHS 品号与物料名称的对应关系。
    /// </summary>
    public class PartMasterInfo
    {
        public int? PartMasterId { get; set; }

        /// <summary>
        /// Excel 来源行号，不映射数据库字段，仅用于导入错误提示。
        /// </summary>
        public int? SourceRowNumber { get; set; }

        public string JHSPartNo { get; set; }

        public string MaterialNo { get; set; }

        public string CustomerMaterialNo { get; set; }

        public string CustomerAbbr { get; set; }

        public string MaterialName { get; set; }

        public string ProcessType { get; set; }

        public string LabelInfo { get; set; }

        public string HasSteelStamp { get; set; }

        public string LabelFormat { get; set; }

        public int? SortOrder { get; set; }

        public string Remark { get; set; }

        public string BatchNo { get; set; }

        public string StandardProcessName { get; set; }

        /// <summary>
        /// 父级零件号。为空表示树的根节点。
        /// </summary>
        public string ParentPartNo { get; set; }

        /// <summary>
        /// 当前零件在父级零件中的组成数量。
        /// </summary>
        public int? ComponentQuantity { get; set; }

        /// <summary>
        /// 组成件对应的 ERP 零件号。
        /// </summary>
        public string ErpPartNo { get; set; }
    }
}
