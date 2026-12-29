using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;
using XHS.Model;

namespace ModuleWorkFlow
{
    /// <summary>
    /// ZX PDA 页面：只负责查询待处理工序和替换二维码，不执行工序动作。
    /// </summary>
    public partial class ZXWorkFlow : Page
    {
        private const string MenuId = "D01";
        private const string ReadPrivilege = "PQUERY";
        private const string WritePrivilege = "PEDIT";
        private const string DefaultStatusId = "Ready";
        private const string GridRowsViewStateKey = "ZXWorkFlow.GridRows";
        private static readonly string[] DefaultExcludedPriceTypes = { "QMJCPD", "PLC" };

        [Serializable]
        private sealed class PageConfig
        {
            public string Page { get; set; }
            public string Station { get; set; }
            public string StatusId { get; set; }
        }

        [Serializable]
        private sealed class ProcessGridRow
        {
            public int RowNumber { get; set; }
            public string Customer { get; set; }
            public string PartNo_Id { get; set; }
            public int ProcessNo { get; set; }
            public string ReplaceQRCode { get; set; }
        }

        private PageConfig Config
        {
            get
            {
                PageConfig config = ViewState["ZXWorkFlow.PageConfig"] as PageConfig;
                if (config == null)
                {
                    config = LoadPageConfig();
                    ViewState["ZXWorkFlow.PageConfig"] = config;
                }

                return config;
            }
        }

        private List<ProcessGridRow> GridRows
        {
            get
            {
                return ViewState[GridRowsViewStateKey] as List<ProcessGridRow>
                    ?? new List<ProcessGridRow>();
            }
            set
            {
                ViewState[GridRowsViewStateKey] = value;
            }
        }

        protected override void OnPreInit(EventArgs e)
        {
            if (Master is DefaultPDASub)
            {
                ((DefaultPDASub)Master).PageTitle = "ZX PDA";
            }

            if (!IsLoggedIn())
            {
                RedirectToLogin(string.Empty);
                return;
            }

            if (!HasPermission(ReadPrivilege))
            {
                RedirectToLogin("没有访问当前 PDA 的查询权限。");
                return;
            }

            base.OnPreInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ClearCurrent();
                ShowMessage("请扫描 QRCode。", true);
            }
        }

        protected void txtQRCode_TextChanged(object sender, EventArgs e)
        {
            string scannedCode = NormalizeScan(txtQRCode.Text);
            txtQRCode.Text = string.Empty;
            List<ProcessGridRow> rows = CaptureGridRows();

            if (scannedCode.Length == 0)
            {
                ShowMessage("请扫描 QRCode。", false);
                return;
            }

            if (rows.Any(item => string.Equals(
                NormalizeScan(item.PartNo_Id),
                scannedCode,
                StringComparison.OrdinalIgnoreCase)))
            {
                ShowMessage("该 QRCode 已扫入，请勿重复扫描。", false);
                return;
            }

            try
            {
                XHS.BLL.XHSPartPartProcess partPartProcess =
                    new XHS.BLL.XHSPartPartProcess();
                List<XHSPartPartProcessInfo> readyProcesses =
                    GetReadyProcesses(partPartProcess, scannedCode);

                if (readyProcesses == null || readyProcesses.Count == 0)
                {
                    ClearCurrent(false);
                    ShowMessage("没有找到对应的 Ready 工序！", false);
                    return;
                }

                if (readyProcesses.Count != 1)
                {
                    ClearCurrent(false);
                    ShowMessage("当前 QRCode 匹配到多条 Ready 工序，请联系管理员确认。", false);
                    return;
                }

                XHSPartPartProcessInfo current = readyProcesses[0];
                rows.Add(new ProcessGridRow
                {
                    RowNumber = rows.Count + 1,
                    Customer = GetCustomerName(current.ModuleId),
                    PartNo_Id = current.PartNo_Id,
                    ProcessNo = current.ProcessNo ?? 0,
                    ReplaceQRCode = current.RelationPartNoId
                });
                GridRows = rows;
                BindProcessGrid(rows);
                btnSave.Visible = true;
                labScanState.Text = "请修改替换QRCode后保存，或继续扫描";
                labMessage.Visible = false;
            }
            catch (Exception ex)
            {
                ClearCurrent(false);
                ShowMessage(ex.Message, false);
            }
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            List<ProcessGridRow> rows = CaptureGridRows();
            if (rows.Count == 0)
            {
                ShowMessage("请先扫描 QRCode。", false);
                return;
            }

            try
            {
                if (!HasPermission(WritePrivilege))
                {
                    throw new InvalidOperationException("没有修改当前 PDA 数据的权限。");
                }

                XHS.BLL.XHSPartPartProcess partPartProcess =
                    new XHS.BLL.XHSPartPartProcess();
                int changedCount = 0;
                foreach (ProcessGridRow row in rows)
                {
                    if (string.IsNullOrWhiteSpace(row.ReplaceQRCode))
                    {
                        continue;
                    }

                    string currentQRCode = NormalizeScan(row.PartNo_Id);
                    string replacementQRCode = NormalizeScan(row.ReplaceQRCode);
                    if (string.Equals(currentQRCode, replacementQRCode,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("替换QRCode不能与当前QRCode相同。");
                    }

                    ValidateReplacementQRCode(partPartProcess, replacementQRCode);
                    if (!partPartProcess.updateQRCode(currentQRCode, replacementQRCode))
                    {
                        throw new InvalidOperationException(
                            "QRCode替换失败，请确认替换序列码尚未被使用。");
                    }

                    changedCount++;
                }

                if (changedCount == 0)
                {
                    throw new InvalidOperationException("没有需要保存的二维码修改。");
                }

                ClearCurrent();
                ShowMessage("二维码修改成功，共处理 " + changedCount + " 条。", true);
            }
            catch (Exception ex)
            {
                Utility.Log.WriteLog("ZXWorkFlow.log", "二维码修改异常：" + ex);
                GridRows = rows;
                BindProcessGrid(rows);
                btnSave.Visible = true;
                labScanState.Text = "保存失败，请修改后重试";
                ShowMessage(ex.Message, false);
            }
        }

        private List<XHSPartPartProcessInfo> GetReadyProcesses(
            XHS.BLL.XHSPartPartProcess partPartProcess,
            string scannedCode)
        {
            string station = NormalizeScan(Config.Station);
            string statusId = NormalizeScan(Config.StatusId);
            if (statusId.Length == 0)
            {
                statusId = DefaultStatusId;
            }

            if (station.Length > 0)
            {
                return partPartProcess.GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
                    scannedCode,
                    station,
                    statusId);
            }

            return partPartProcess.GetReadyPartProcessesByPartNoIdExcludingPriceTypes(
                scannedCode,
                statusId,
                DefaultExcludedPriceTypes);
        }

        private static PageConfig LoadPageConfig()
        {
            string path = System.Web.HttpContext.Current == null
                ? string.Empty
                : System.Web.HttpContext.Current.Server.MapPath(
                    "~/Json/Pda/Profiles/ZXWorkFlow.json");
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return new PageConfig { Page = "ZXWorkFlow", StatusId = DefaultStatusId };
            }

            PageConfig config = new JavaScriptSerializer()
                .Deserialize<PageConfig>(File.ReadAllText(path));
            return config ?? new PageConfig
            {
                Page = "ZXWorkFlow",
                StatusId = DefaultStatusId
            };
        }

        private void BindProcessGrid(IList<ProcessGridRow> rows)
        {
            List<ProcessGridRow> normalizedRows = (rows ?? new List<ProcessGridRow>())
                .Select((item, index) =>
                {
                    item.RowNumber = index + 1;
                    return item;
                })
                .ToList();
            gvPartProcesses.DataSource = normalizedRows;
            gvPartProcesses.DataBind();
        }

        private List<ProcessGridRow> CaptureGridRows()
        {
            List<ProcessGridRow> rows = GridRows ?? new List<ProcessGridRow>();
            List<string> replacementValues = GetPostedGridValues("txtReplaceQRCode");
            for (int index = 0; index < rows.Count; index++)
            {
                if (index < replacementValues.Count)
                {
                    rows[index].ReplaceQRCode = replacementValues[index];
                }
                rows[index].RowNumber = index + 1;
            }

            return rows;
        }

        private List<string> GetPostedGridValues(string controlSuffix)
        {
            if (Request == null || Request.Form == null)
            {
                return new List<string>();
            }

            return Request.Form.AllKeys
                .Where(item => !string.IsNullOrWhiteSpace(item)
                    && item.EndsWith("$" + controlSuffix,
                        StringComparison.OrdinalIgnoreCase))
                .Select(item => NormalizeScan(Request.Form[item]))
                .ToList();
        }

        private static void ValidateReplacementQRCode(
            XHS.BLL.XHSPartPartProcess partPartProcess,
            string replacementQRCode)
        {
            List<XHSPartPartProcessInfo> replacementProcesses =
                partPartProcess.GetPartProcessesByPartNoId(replacementQRCode);
            XHSPartPartProcessInfo firstProcess = (replacementProcesses
                    ?? new List<XHSPartPartProcessInfo>())
                .Where(item => item != null)
                .OrderBy(item => item.ProcessOrder ?? int.MaxValue)
                .ThenBy(item => item.Id ?? int.MaxValue)
                .FirstOrDefault();

            if (firstProcess == null)
            {
                throw new InvalidOperationException("替换序列码不存在，不能执行替换。");
            }

            if (!string.Equals(firstProcess.ProcessName, "气密检查",
                    StringComparison.OrdinalIgnoreCase)
                || !string.Equals(firstProcess.StatusName, "就绪",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "替换序列码的第一道工序必须是气密检查且状态为就绪，当前不符合条件。");
            }
        }

        private void ClearCurrent(bool clearGrid = true)
        {
            btnSave.Visible = false;
            labScanState.Text = "等待扫描 QRCode";
            if (clearGrid)
            {
                GridRows = new List<ProcessGridRow>();
                gvPartProcesses.DataSource = new List<ProcessGridRow>();
                gvPartProcesses.DataBind();
            }
        }

        private static string GetCustomerName(string moduleId)
        {
            switch ((moduleId ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "SQSD": return "上汽时代";
                case "XWD": return "欣旺达";
                default: return moduleId;
            }
        }

        private bool HasPermission(string privilegeName)
        {
            if (Session != null && Session["isadmin"] is bool
                && (bool)Session["isadmin"])
            {
                return true;
            }

            System.Collections.IList privileges = Session == null
                ? null
                : Session["iprivate"] as System.Collections.IList;
            if (privileges == null || string.IsNullOrWhiteSpace(privilegeName))
            {
                return false;
            }

            foreach (object privilege in privileges)
            {
                string privilegeMenuId = Convert.ToString(
                    GetPrivilegeMember(privilege, "menuid"));
                if (!string.Equals(privilegeMenuId, MenuId,
                    StringComparison.OrdinalIgnoreCase)) continue;

                int value;
                return int.TryParse(Convert.ToString(
                    GetPrivilegeMember(privilege, privilegeName)), out value)
                    && value > 0;
            }

            return false;
        }

        private static object GetPrivilegeMember(object privilege, string memberName)
        {
            if (privilege == null) return null;
            Type type = privilege.GetType();
            System.Reflection.PropertyInfo property = type.GetProperties(
                    System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public)
                .FirstOrDefault(item => string.Equals(item.Name, memberName,
                    StringComparison.OrdinalIgnoreCase));
            if (property != null) return property.GetValue(privilege, null);

            System.Reflection.FieldInfo field = type.GetFields(
                    System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public)
                .FirstOrDefault(item => string.Equals(item.Name, memberName,
                    StringComparison.OrdinalIgnoreCase));
            return field == null ? null : field.GetValue(privilege);
        }

        private bool IsLoggedIn()
        {
            return Session != null
                && Session["islogin"] is bool
                && (bool)Session["islogin"]
                && !string.IsNullOrWhiteSpace(Convert.ToString(Session["userid"]));
        }

        private void RedirectToLogin(string message)
        {
            string loginUrl = ResolveUrl("~/login.aspx");
            string returnUrl = Request.RawUrl;
            string url = loginUrl + "?ReturnUrl="
                + Server.UrlEncode(returnUrl);
            if (!string.IsNullOrWhiteSpace(message))
            {
                url += "&LoginMessage=NoPermission&PermissionName="
                    + Server.UrlEncode(message);
            }

            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void ShowMessage(string message, bool success)
        {
            labMessage.Text = message ?? string.Empty;
            labMessage.Visible = true;
            labMessage.CssClass = success
                ? "workflow-status workflow-ok"
                : "workflow-status workflow-error";
        }

        private static string NormalizeScan(string value)
        {
            return (value ?? string.Empty)
                .Replace("\r", string.Empty)
                .Replace("\n", string.Empty)
                .Trim();
        }
    }
}
