using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Configuration;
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
    /// LABEL_BINDING 历史记录列表。
    /// </summary>
    public partial class LabelBindingRecordList : Page
    {
        protected string menuname = "";
        protected string parentmenuname = "";
        private string menuid = "C02";
        private bool bindingGridPlaceholder;

        private string ScanFlowCode
        {
            get { return (Request.QueryString["scanstep"] ?? string.Empty).Trim(); }
        }

        private bool IsScanFlowQuery
        {
            get { return ScanFlowCode.Length > 0; }
        }

        protected override void OnInit(EventArgs e)
        {
            Load += Page_Load;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            PartTmenu menuService = new PartTmenu();
            PartTmenuInfo menuInfo = menuService.findbykey(menuid);
            menuname = menuInfo == null ? "扫码记录" : menuInfo.Menuname;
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
            if (ModuleWorkFlow.BLL.Private.checkPrivate(this, menuid, "PQUERY"))
            {
                ConfigureGrid(IsScanFlowQuery);

                if (!IsPostBack)
                {
                    SetDefaultDateRange();
                    BindData();
                }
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

            if (IsScanFlowQuery)
            {
                BindWxpdaData(startTime, endDate);
                return;
            }

            DataTable records = new LabelBindingRecord().GetRecords(
                TextBox_CustomerProductNo.Text,
                string.Empty,
                startTime,
                endDate);
            if (records == null || records.Rows.Count == 0)
            {
                BindEmptyGrid();
            }
            else
            {
                MainDataGrid.DataSource = records;
                MainDataGrid.DataBind();
            }
            Label_Message.Text = string.Format(CultureInfo.InvariantCulture, "共查询到 {0} 条绑定记录。", records.Rows.Count);
        }

        private void BindWxpdaData(DateTime startTime, DateTime endDate)
        {
            string productFilter = (TextBox_CustomerProductNo.Text ?? string.Empty).Trim();

            string scanContentLike = string.IsNullOrWhiteSpace(productFilter)
                ? "%%"
                : "%" + productFilter.Replace("%", "[%]").Replace("_", "[_]") + "%";

            List<ScanFlowScanRecordInfo> records = new ScanFlowScanRecord()
                .GetScanRecords(ScanFlowCode, string.Empty, scanContentLike, startTime, endDate);
            List<PartMasterInfo> partMasters = new XHS.BLL.PartMaster().GetPartMasters() ?? new List<PartMasterInfo>();
            Dictionary<string, string> partNoByTask = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ScanFlowScanRecordInfo record in records ?? new List<ScanFlowScanRecordInfo>())
            {
                string partNo = string.Equals(record.StepCode, "PART", StringComparison.OrdinalIgnoreCase)
                    ? (record.ScanContent ?? string.Empty).Trim()
                    : string.Equals(record.StepCode, "ASSEMBLY", StringComparison.OrdinalIgnoreCase)
                        ? ExtractPartCodeFromQr(record.ScanContent)
                        : string.Empty;
                if (!string.IsNullOrWhiteSpace(partNo) && !string.IsNullOrWhiteSpace(record.BindingTaskId))
                {
                    partNoByTask[record.BindingTaskId] = partNo;
                }
            }

            List<WxpdaRecordRow> rows = new List<WxpdaRecordRow>();
            foreach (ScanFlowScanRecordInfo record in records ?? new List<ScanFlowScanRecordInfo>())
            {
                string partNo = !string.IsNullOrWhiteSpace(record.BindingTaskId)
                    && partNoByTask.TryGetValue(record.BindingTaskId, out string taskPartNo)
                    ? taskPartNo
                    : string.Equals(record.StepCode, "PART", StringComparison.OrdinalIgnoreCase)
                        ? (record.ScanContent ?? string.Empty).Trim()
                        : string.Empty;
                string bushingCode = string.Equals(record.StepCode, "BUSHING", StringComparison.OrdinalIgnoreCase)
                    ? ExtractPartCodeFromQr(record.ScanContent)
                    : string.Empty;
                rows.Add(new WxpdaRecordRow
                {
                    PartNo = partNo,
                    PartName = FindPartName(partMasters, partNo),
                    BushingCode = bushingCode,
                    BushingName = FindPartName(partMasters, bushingCode),
                    ScanContent = record.ScanContent,
                    ScanTimeText = record.ScanTime.HasValue ? record.ScanTime.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : string.Empty,
                    ScanUser = record.ScanUser
                });
            }

            MainDataGrid.DataSource = rows.Count == 0 ? new List<WxpdaRecordRow> { new WxpdaRecordRow() } : rows;
            bindingGridPlaceholder = rows.Count == 0;
            MainDataGrid.DataBind();
            bindingGridPlaceholder = false;
            Label_Message.Text = string.Format(CultureInfo.InvariantCulture, "流程 {0} 共查询到 {1} 条扫码记录。", ScanFlowCode, rows.Count);
        }

        private void ConfigureGrid(bool wxpda)
        {
            if (MainDataGrid.Columns.Count < 9)
            {
                return;
            }

            MainDataGrid.Columns[0].Visible = !wxpda;
            MainDataGrid.Columns[1].Visible = true;
            MainDataGrid.Columns[2].Visible = true;
            MainDataGrid.Columns[3].Visible = true;
            MainDataGrid.Columns[4].Visible = true;
            MainDataGrid.Columns[5].Visible = true;
            MainDataGrid.Columns[6].Visible = true;
            MainDataGrid.Columns[7].Visible = wxpda;
            MainDataGrid.Columns[8].Visible = false;
            if (!wxpda)
            {
                return;
            }

            string[] fields = { "PartNo", "PartName", "BushingCode", "BushingName", "ScanContent", "ScanTimeText", "ScanUser" };
            string[] headers = { "车架编号", "车架名称", "衬套编码", "衬套名称", "二维码", "扫码时间", "操作者" };
            for (int i = 0; i < fields.Length; i++)
            {
                BoundField field = MainDataGrid.Columns[i + 1] as BoundField;
                if (field != null)
                {
                    field.DataField = fields[i];
                    field.HeaderText = headers[i];
                }
            }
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

        private static string ExtractPartCodeFromQr(string scanContent)
        {
            if (string.IsNullOrWhiteSpace(scanContent))
            {
                return string.Empty;
            }

            const string fieldPrefix = "10#";
            int start = scanContent.IndexOf(fieldPrefix, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                return string.Empty;
            }

            start += fieldPrefix.Length;
            int end = scanContent.IndexOf('$', start);
            return (end < 0 ? scanContent.Substring(start) : scanContent.Substring(start, end - start)).Trim();
        }

        private void BindEmptyGrid()
        {
            DataTable table = new DataTable();
            table.Columns.Add("CustomerPartNo");
            table.Columns.Add("WorkOrderNo");
            table.Columns.Add("FactoryBarcode");
            table.Columns.Add("JHSPartNo");
            table.Columns.Add("JHSBatchNo");
            table.Columns.Add("LabelQtyText");
            table.Columns.Add("ScanTimeText");
            table.Columns.Add("ScanUser");
            table.Rows.Add(table.NewRow());

            bindingGridPlaceholder = true;
            MainDataGrid.DataSource = table;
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

        public sealed class WxpdaRecordRow
        {
            public string PartNo { get; set; }
            public string PartName { get; set; }
            public string BushingCode { get; set; }
            public string BushingName { get; set; }
            public string ScanContent { get; set; }
            public string ScanTimeText { get; set; }
            public string ScanUser { get; set; }
        }

    }
}

