using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using BLL;
using ModuleWorkFlow.BLL;
using ModuleWorkFlow.Model;
using XHS.Model;

namespace ModuleWorkFlow
{
    /// <summary>
    /// WXPDA_BUSHING 扫码记录查询页面。
    /// </summary>
    public partial class LabelBindingScanRecordList : Page
    {
        private const string FlowCode = "WXPDA_BUSHING";
        private readonly global::BLL.ScanFlowScanRecord scanRecord = new global::BLL.ScanFlowScanRecord();
        private readonly string menuid = "C02";
        private bool bindingGridPlaceholder;

        protected string menuname = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            PartTmenuInfo menu = new PartTmenu().findbykey(menuid);
            menuname = menu == null ? "扫码记录" : menu.Menuname;
            if (Master is DefaultSub master)
                master.Menuname = menuname;

            if (Session["userid"] == null)
            {
                Response.Redirect("login.aspx");
                return;
            }

            if (!ModuleWorkFlow.BLL.Private.checkPrivate(this, menuid, "PQUERY"))
                return;

            if (!IsPostBack)
            {
                SetDefaultDateRange();
                BindData();
            }
        }

        protected void Button_Search_Click(object sender, EventArgs e)
        {
            MainDataGrid.PageIndex = 0;
            BindData();
        }

        protected void MainDataGrid_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            MainDataGrid.PageIndex = e.NewPageIndex;
            BindData();
        }

        protected void MainDataGrid_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (bindingGridPlaceholder && e.Row.RowType == DataControlRowType.DataRow)
                e.Row.Visible = false;
        }

        private void BindData()
        {
            DateTime startTime;
            DateTime endTime;
            if (!TryParseSearchTime(TextBox_StartTime.Text, out startTime)
                || !TryParseSearchTime(TextBox_EndTime.Text, out endTime))
            {
                Label_Message.Text = "请输入有效的开始时间和结束时间。";
                BindEmptyGrid();
                return;
            }

            if (!TextBox_StartTime.Text.Contains("T"))
                startTime = startTime.Date;
            if (!TextBox_EndTime.Text.Contains("T"))
                endTime = endTime.Date.AddDays(1);
            if (startTime >= endTime)
            {
                Label_Message.Text = "开始时间必须早于结束时间。";
                BindEmptyGrid();
                return;
            }

            List<ScanFlowScanRecordInfo> records = scanRecord.GetScanRecords(
                FlowCode,
                TextBox_BindingTaskId.Text,
                TextBox_StepCode.Text,
                TextBox_ScanContent.Text,
                startTime,
                endTime);
            if (records == null || records.Count == 0)
            {
                BindEmptyGrid();
                Label_Message.Text = "没有查询到扫码记录。";
                return;
            }

            List<ScanRecordRow> rows = new List<ScanRecordRow>();
            foreach (ScanFlowScanRecordInfo record in records)
                rows.Add(ToRow(record));

            MainDataGrid.DataSource = rows;
            MainDataGrid.DataBind();
            Label_Message.Text = string.Format(CultureInfo.InvariantCulture, "共查询到 {0} 条扫码记录。", rows.Count);
        }

        private void BindEmptyGrid()
        {
            bindingGridPlaceholder = true;
            MainDataGrid.DataSource = new List<ScanRecordRow> { new ScanRecordRow() };
            MainDataGrid.DataBind();
            bindingGridPlaceholder = false;
        }

        private static ScanRecordRow ToRow(ScanFlowScanRecordInfo record)
        {
            return new ScanRecordRow
            {
                RecordId = record.RecordId.HasValue ? record.RecordId.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                BindingTaskId = record.BindingTaskId,
                StepCode = record.StepCode,
                StepName = record.StepName,
                SeqNo = record.SeqNo.HasValue ? record.SeqNo.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                ScanContent = record.ScanContent,
                RuleName = record.RuleName,
                BarcodeType = record.BarcodeType,
                Status = record.Status,
                ScanUser = record.ScanUser,
                DeviceInfo = record.DeviceInfo,
                ScanTimeText = record.ScanTime.HasValue ? record.ScanTime.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : string.Empty
            };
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

        public sealed class ScanRecordRow
        {
            public string RecordId { get; set; }
            public string BindingTaskId { get; set; }
            public string StepCode { get; set; }
            public string StepName { get; set; }
            public string SeqNo { get; set; }
            public string ScanContent { get; set; }
            public string RuleName { get; set; }
            public string BarcodeType { get; set; }
            public string Status { get; set; }
            public string ScanUser { get; set; }
            public string DeviceInfo { get; set; }
            public string ScanTimeText { get; set; }
        }
    }
}
