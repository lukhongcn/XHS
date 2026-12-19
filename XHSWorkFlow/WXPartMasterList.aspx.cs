using BLL;
using ModuleWorkFlow.business;
using ModuleWorkFlow.BLL;
using ModuleWorkFlow.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using XHS.BLL;
using XHS.Model;

namespace ModuleWorkFlow
{
    /// <summary>
    /// WX 压装衬套零件主数据列表页面。
    /// </summary>
    public partial class WXPartMasterList : Page
    {
        protected string menuname = "";
        protected string parentmenuname = "";
        private const string MenuId = "E01";

        protected override void OnInit(EventArgs e)
        {
            Load += Page_Load;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            PartTmenu menuService = new PartTmenu();
            var menuInfo = menuService.findbykey(MenuId);
            menuname = menuInfo == null ? "WX压装衬套主数据" : menuInfo.Menuname;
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
            if (!ModuleWorkFlow.BLL.Private.checkPrivate(this, MenuId, "PQUERY"))
            {
                return;
            }

            if (!IsPostBack)
            {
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

            return "标签管理";
        }

        protected void lnkbutton_search_Click(object sender, EventArgs e)
        {
            MainDataGrid.CurrentPageIndex = 0;
            BindData();
        }

        protected void MainDataGrid_PageIndexChanged(object source, DataGridPageChangedEventArgs e)
        {
            MainDataGrid.CurrentPageIndex = e.NewPageIndex;
            BindData();
        }

        protected string FormatMultiline(object value)
        {
            string text = Convert.ToString(value);
            if (string.IsNullOrWhiteSpace(text))
            {
                return "-";
            }

            return EncodeMultiline(text);
        }

        protected string FormatBushingSuppliers(object value)
        {
            string remark = Convert.ToString(value);
            const string marker = "衬套厂家=";
            if (string.IsNullOrWhiteSpace(remark))
            {
                return "-";
            }

            int markerIndex = remark.IndexOf(marker, StringComparison.Ordinal);
            if (markerIndex < 0)
            {
                return "-";
            }

            string suppliers = remark.Substring(markerIndex + marker.Length).Trim();
            return string.IsNullOrWhiteSpace(suppliers) ? "-" : EncodeMultiline(suppliers);
        }

        protected string FormatTraceCode(object value)
        {
            return FormatRemarkValue(value, "追溯件代码=");
        }

        protected string FormatTraceGroupNo(object value)
        {
            return FormatRemarkValue(value, "追溯件组号=");
        }

        private static string FormatRemarkValue(object value, string marker)
        {
            string remark = Convert.ToString(value);
            if (string.IsNullOrWhiteSpace(remark) || string.IsNullOrWhiteSpace(marker))
            {
                return "-";
            }

            int markerIndex = remark.IndexOf(marker, StringComparison.Ordinal);
            if (markerIndex < 0)
            {
                return "-";
            }

            int valueStart = markerIndex + marker.Length;
            int valueEnd = remark.IndexOf(';', valueStart);
            if (valueEnd < 0)
            {
                valueEnd = remark.IndexOf('；', valueStart);
            }

            string result = (valueEnd < 0
                ? remark.Substring(valueStart)
                : remark.Substring(valueStart, valueEnd - valueStart)).Trim();
            return string.IsNullOrWhiteSpace(result) ? "-" : HttpUtility.HtmlEncode(result);
        }

        protected string FormatRemark(object value)
        {
            string remark = Convert.ToString(value);
            if (string.IsNullOrWhiteSpace(remark))
            {
                return "-";
            }

            const string marker = "衬套厂家=";
            int markerIndex = remark.IndexOf(marker, StringComparison.Ordinal);
            string generalRemark = markerIndex < 0
                ? remark
                : remark.Substring(0, markerIndex).TrimEnd(' ', ';', '；', '\r', '\n');
            return string.IsNullOrWhiteSpace(generalRemark) ? "-" : EncodeMultiline(generalRemark);
        }

        private static string EncodeMultiline(string value)
        {
            string normalized = (value ?? string.Empty)
                .Replace("\r\n", "\n")
                .Replace("\r", "\n");
            return HttpUtility.HtmlEncode(normalized).Replace("\n", "<br />");
        }

        private void BindData()
        {
            List<PartMasterInfo> partMasterInfos = new PartMaster().GetRootPartMastersByCustomerAbbr(
                "WX",
                TextBox_JHSPartNo.Text.Trim(),
                string.Empty);

            MainDataGrid.DataKeyField = "PartMasterId";
            MainDataGrid.DataSource = partMasterInfos;
            MainDataGrid.DataBind();
            Label_Message.Text = string.Format("共查询到 {0} 条根零件主数据。", partMasterInfos.Count);
        }

        private void ShowMessage(string message)
        {
            Label_Message.Text = message;
            string script = string.Format(
                "showMessageModal('{0}');",
                HttpUtility.JavaScriptStringEncode(message ?? string.Empty));
            ClientScript.RegisterStartupScript(GetType(), "WXPartMasterListMessage", script, true);
        }
    }
}
