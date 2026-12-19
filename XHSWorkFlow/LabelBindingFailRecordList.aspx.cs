using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Configuration;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using BLL;
using ModuleWorkFlow.BLL;
using ModuleWorkFlow.Model;
using XHS.Model;

namespace ModuleWorkFlow
{
    /// <summary>
    /// LABEL_BINDING PDA 扫描失败记录列表。
    /// </summary>
    public partial class LabelBindingFailRecordList : Page
    {
        protected string menuname = "";
        protected string parentmenuname = "";
        private const string MenuId = "C03";
        private bool bindingGridPlaceholder;

        private string ScanFlowCode
        {
            get { return (Request.QueryString["scanstep"] ?? string.Empty).Trim(); }
        }

        protected override void OnInit(EventArgs e)
        {
            Load += Page_Load;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            PartTmenu menuService = new PartTmenu();
            PartTmenuInfo menuInfo = menuService.findbykey(MenuId);
            menuname = menuInfo == null ? "扫码失败记录" : menuInfo.Menuname;
            parentmenuname = ResolveParentMenuName(menuService, menuInfo);
            if (Master is DefaultSub master)
            {
                master.Menuname = menuname;
            }
            if (Session["userid"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }
            if (ModuleWorkFlow.BLL.Private.checkPrivate(this, MenuId, "PQUERY") && !IsPostBack)
            {
                SetDefaultDateRange();
                BindData();
            }
        }

        private static string ResolveParentMenuName(PartTmenu menuService, PartTmenuInfo menuInfo)
        {
            if (menuInfo != null && menuInfo.ParentId > 0)
            {
                IList menus = menuService.GetTmenuInfos(0, ConfigurationSettings.AppSettings["menu"]);
                foreach (PartTmenuInfo menu in menus)
                {
                    if (menu.Id == menuInfo.ParentId)
                    {
                        return menu.Menuname;
                    }
                }
            }

            return "追溯系统";
        }

        protected void Button_Search_Click(object sender, EventArgs e)
        {
            if (!ModuleWorkFlow.BLL.Private.checkPrivate(this, MenuId, "PQUERY")) return;
            MainDataGrid.PageIndex = 0;
            BindData();
        }

        protected void MainDataGrid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            if (!ModuleWorkFlow.BLL.Private.checkPrivate(this, MenuId, "PQUERY")) return;
            MainDataGrid.PageIndex = e.NewPageIndex;
            BindData();
        }

        protected void MainDataGrid_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (bindingGridPlaceholder && e.Row.RowType == DataControlRowType.DataRow)
            {
                e.Row.Visible = false;
            }
        }

        private void BindData()
        {
            DateTime startTime;
            DateTime endDate;
            if (!TryParseSearchTime(TextBox_StartTime.Text, out startTime)
                || !TryParseSearchTime(TextBox_EndTime.Text, out endDate))
            {
                Label_Message.Text = "请输入有效的开始时间和结束时间。";
                BindEmptyGrid();
                return;
            }

            if (!TextBox_StartTime.Text.Contains("T")) startTime = startTime.Date;
            if (!TextBox_EndTime.Text.Contains("T")) endDate = endDate.Date.AddDays(1);
            if (startTime >= endDate)
            {
                Label_Message.Text = "开始时间必须早于结束时间。";
                BindEmptyGrid();
                return;
            }

            List<LabelBindingPdaScanFailureInfo> records = new LabelBindingFailure().GetRecords(
                TextBox_ScanRawCode.Text,
                string.Empty,
                ScanFlowCode,
                startTime,
                endDate);
            if (records == null || records.Count == 0)
            {
                BindEmptyGrid();
            }
            else
            {
                List<PartMasterInfo> partMasters = new XHS.BLL.PartMaster().GetPartMasters()
                    ?? new List<PartMasterInfo>();
                MainDataGrid.DataSource = records.Select(record => ToRow(record, partMasters)).ToList();
                MainDataGrid.DataBind();
            }
            Label_Message.Text = string.Format(CultureInfo.InvariantCulture, "共查询到 {0} 条失败记录。", records == null ? 0 : records.Count);
        }

        private void BindEmptyGrid()
        {
            bindingGridPlaceholder = true;
            MainDataGrid.DataSource = new List<FailureRecordRow> { new FailureRecordRow() };
            MainDataGrid.DataBind();
            bindingGridPlaceholder = false;
        }

        private void SetDefaultDateRange()
        {
            DateTime today = DateTime.Today;
            TextBox_StartTime.Text = today.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
            TextBox_EndTime.Text = today.AddDays(1).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        }

        private static bool TryParseSearchTime(string text, out DateTime value)
        {
            return DateTime.TryParseExact(
                text,
                new[] { "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out value);
        }

        private static FailureRecordRow ToRow(
            LabelBindingPdaScanFailureInfo record,
            List<PartMasterInfo> partMasters)
        {
            string partNo = ResolvePartNo(record);
            string bushingCode = ResolveBushingCode(record);
            return new FailureRecordRow
            {
                PartNo = partNo,
                PartName = FindPartName(partMasters, partNo),
                BushingCode = bushingCode,
                BushingName = FindPartName(partMasters, bushingCode),
                ScanContent = record.ScanRawCode,
                ScanTimeText = record.ScanTime.HasValue ? record.ScanTime.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : "",
                ScanStage = record.ScanStage,
                FailureType = record.FailureType,
                FailureReason = record.FailureReason,
                ScanRawCode = record.ScanRawCode,
                CustomerRawCode = record.CustomerRawCode,
                ParsedBarcodeType = record.ParsedBarcodeType,
                ParsedPartNo = record.ParsedPartNo,
                ParsedBatchNo = record.ParsedBatchNo,
                ParsedQtyText = record.ParsedQty.HasValue ? record.ParsedQty.Value.ToString("0.####", CultureInfo.InvariantCulture) : "",
                OperatorName = record.OperatorName,
                IsProcessedText = record.IsProcessed ? "是" : "否"
            };
        }

        private static string ResolvePartNo(LabelBindingPdaScanFailureInfo record)
        {
            if (!string.IsNullOrWhiteSpace(record.ParsedPartNo))
            {
                return record.ParsedPartNo.Trim();
            }

            if (string.Equals(record.ScanStage, "CUSTOMER", StringComparison.OrdinalIgnoreCase)
                || string.Equals(record.ScanStage, "ASSEMBLY", StringComparison.OrdinalIgnoreCase))
            {
                string partNo = ExtractPartCodeFromQr(record.ScanRawCode);
                if (!string.IsNullOrWhiteSpace(partNo))
                {
                    return partNo;
                }

                return ExtractPartCodeFromQr(record.CustomerRawCode);
            }

            return string.Empty;
        }

        private static string ResolveBushingCode(LabelBindingPdaScanFailureInfo record)
        {
            if (!string.Equals(record.ScanStage, "BUSHING", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(record.ParsedBarcodeType, "Bushing", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            string bushingCode = ExtractPartCodeFromQr(record.ScanRawCode);
            return string.IsNullOrWhiteSpace(bushingCode)
                ? (record.ParsedPartNo ?? string.Empty).Trim()
                : bushingCode;
        }

        private static string ExtractPartCodeFromQr(string scanContent)
        {
            if (string.IsNullOrWhiteSpace(scanContent))
            {
                return string.Empty;
            }

            const string prefix = "10#";
            int start = scanContent.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                return string.Empty;
            }

            start += prefix.Length;
            int end = scanContent.IndexOf('$', start);
            return (end < 0 ? scanContent.Substring(start) : scanContent.Substring(start, end - start)).Trim();
        }

        private static string FindPartName(List<PartMasterInfo> partMasters, string partNo)
        {
            if (string.IsNullOrWhiteSpace(partNo))
            {
                return string.Empty;
            }

            foreach (PartMasterInfo item in partMasters)
            {
                if (string.Equals(item.JHSPartNo, partNo, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.CustomerMaterialNo, partNo, StringComparison.OrdinalIgnoreCase))
                {
                    return item.MaterialName ?? string.Empty;
                }
            }

            return string.Empty;
        }

        private sealed class FailureRecordRow
        {
            public string PartNo { get; set; }
            public string PartName { get; set; }
            public string BushingCode { get; set; }
            public string BushingName { get; set; }
            public string ScanContent { get; set; }
            public string ScanTimeText { get; set; }
            public string ScanStage { get; set; }
            public string FailureType { get; set; }
            public string FailureReason { get; set; }
            public string ScanRawCode { get; set; }
            public string CustomerRawCode { get; set; }
            public string ParsedBarcodeType { get; set; }
            public string ParsedPartNo { get; set; }
            public string ParsedBatchNo { get; set; }
            public string ParsedQtyText { get; set; }
            public string OperatorName { get; set; }
            public string IsProcessedText { get; set; }
        }
    }
}
