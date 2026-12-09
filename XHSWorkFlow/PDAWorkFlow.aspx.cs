using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using XHS.Model;
using XHS.service;

namespace ModuleWorkFlow
{
    /// <summary>
    /// JSON 驱动的工序质量判定 PDA 页面。
    /// </summary>
    public partial class PDAWorkFlow : Page
    {
        private const string ProcessId = "QMZCPD";
        private const string ReadyStatusId = "Ready";
        private readonly PdaWorkFlowJsonRuntime runtime = new PdaWorkFlowJsonRuntime();
        private PdaWorkFlowDefinition definition;
        private string configurationError;

        private string ProfileId
        {
            get { return Convert.ToString(Request.QueryString["profile"]).Trim(); }
        }

        private PdaWorkFlowDefinition Definition
        {
            get
            {
                if (definition == null && string.IsNullOrWhiteSpace(configurationError))
                {
                    try
                    {
                        definition = runtime.Load(ProfileId);
                    }
                    catch (Exception ex)
                    {
                        configurationError = ex.Message;
                    }
                }

                return definition;
            }
        }

        protected override void OnPreInit(EventArgs e)
        {
            PdaWorkFlowDefinition loadedDefinition = Definition;
            if (loadedDefinition != null && Master is DefaultPDASub)
            {
                ((DefaultPDASub)Master).PageTitle = loadedDefinition.Profile.PageTitle;
            }

            if (!IsLoggedIn())
            {
                RedirectToLogin(string.Empty);
                return;
            }

            if (loadedDefinition != null && !HasPermission(loadedDefinition.Profile.Permission.Read))
            {
                RedirectToLogin("没有访问当前 PDA 的查询权限。");
                return;
            }

            base.OnPreInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(configurationError))
            {
                ShowMessage("PDA 配置错误：" + configurationError, false);
                txtQRCode.Enabled = false;
                return;
            }

            if (!IsPdaPermissionAllowed())
            {
                return;
            }

            if (!IsPostBack)
            {
                BindActions();
                ClearCurrent();
                ShowMessage("请扫描 QRCode。", true);
            }
            else
            {
                BindActions();
            }
        }

        protected void txtQRCode_TextChanged(object sender, EventArgs e)
        {
            if (!IsPdaPermissionAllowed()) return;

            string rawCode = NormalizeScan(txtQRCode.Text);
            txtQRCode.Text = string.Empty;
            ClearCurrent();

            if (rawCode.Length == 0)
            {
                ShowMessage("请扫描 QRCode。", false);
                return;
            }

            try
            {
                // 当前 QRCode 约定为 partno_id；如果后续二维码有专用格式，只需替换此算子。
                string partNoId = ResolvePartNoId(rawCode);
                List<XHSPartPartProcessInfo> processes =
                    new XHS.BLL.XHSPartPartProcess()
                        .GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
                            partNoId,
                            ProcessId,
                            ReadyStatusId);

                if (processes == null || processes.Count == 0)
                {
                    ShowMessage("未找到可处理的 QMZCPD Ready 工序。", false);
                    return;
                }

                BindProcesses(processes);
                if (processes.Count != 1)
                {
                    ShowMessage("同一个 QRCode 匹配到多条待判工序，请联系管理员确认。", false);
                    return;
                }

                XHSPartPartProcessInfo process = processes[0];
                hidPartNoId.Value = process.PartNo_Id ?? partNoId;
                hidPartProcessId.Value = process.Id.HasValue ? process.Id.Value.ToString() : string.Empty;
                SetCurrentLabels(process);
                labScanState.Text = "已找到待判工序，请选择动作";
                labActionInfo.Text = "零件：" + process.PartNo_Id + "，工序：" + process.ProcessId + "，状态：" + process.StatusId;
                pnlActionModal.Visible = true;
                ShowMessage("已找到待判工序。", true);
            }
            catch (Exception ex)
            {
                Utility.Log.WriteLog("PDAWorkFlow.log", "扫描处理异常：" + ex);
                ShowMessage("扫描处理失败，请联系管理员。", false);
            }
        }

        protected void repActions_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!IsPdaPermissionAllowed() || Definition == null) return;

            if (!HasPermission(Definition.Profile.Permission.Write))
            {
                ShowMessage("没有执行 PDA 动作的权限。", false);
                return;
            }

            string actionCode = Convert.ToString(e.CommandArgument).Trim();
            try
            {
                PdaActionDefinition action = runtime.ValidateAction(Definition, actionCode);
                if (string.IsNullOrWhiteSpace(action.TargetStatusId))
                {
                    ShowMessage("动作没有配置目标状态，未执行更新。", false);
                    return;
                }

                if (Requires(action, "scrapReason") && string.IsNullOrWhiteSpace(txtScrapReason.Text))
                {
                    pnlActionModal.Visible = true;
                    ShowMessage("报废时必须填写报废原因。", false);
                    txtScrapReason.Focus();
                    return;
                }

                XHSPartPartProcessInfo current = LoadCurrentReadyProcess();
                if (current == null)
                {
                    pnlActionModal.Visible = false;
                    ShowMessage("当前工序状态已经改变，请重新扫描。", false);
                    return;
                }

                int affectedRows = UpdateByExistingSource(current, action, actionCode);
                if (affectedRows <= 0)
                {
                    pnlActionModal.Visible = false;
                    ShowMessage("没有更新到工序记录，可能已被其他人处理，请重新扫描。", false);
                    return;
                }

                pnlActionModal.Visible = false;
                txtScrapReason.Text = string.Empty;
                RebindAfterAction(current.PartNo_Id);
                ShowMessage("动作“" + action.Text + "”处理成功。", true);
            }
            catch (PdaWorkFlowActionException ex)
            {
                ShowMessage(ex.Message, false);
            }
            catch (Exception ex)
            {
                Utility.Log.WriteLog("PDAWorkFlow.log", "动作处理异常：" + ex);
                ShowMessage("动作处理失败，请联系管理员。", false);
            }
        }

        protected void btnActionCancel_Click(object sender, EventArgs e)
        {
            if (!IsPdaPermissionAllowed()) return;
            pnlActionModal.Visible = false;
            txtScrapReason.Text = string.Empty;
            ShowMessage("已取消动作，请重新扫描。", true);
            FocusScan();
        }

        private int UpdateByExistingSource(
            XHSPartPartProcessInfo current,
            PdaActionDefinition action,
            string actionCode)
        {
            if (!current.ProcessNo.HasValue || !current.ProcessOrder.HasValue)
            {
                throw new InvalidOperationException("当前工序缺少 processno 或 processorder，不能更新。");
            }

            List<ModuleWorkFlow.Model.PartPartProcessInfo> existingProcesses =
                new ModuleWorkFlow.BLL.PartPartProcess().getListPartProcessInfo(
                    current.ModuleId,
                    current.PartNo_Id) ?? new List<ModuleWorkFlow.Model.PartPartProcessInfo>();

            ModuleWorkFlow.Model.PartPartProcessInfo source = existingProcesses.FirstOrDefault(item =>
                item != null
                && item.ProcessNo == current.ProcessNo.Value
                && string.Equals(item.PartNo_Id, current.PartNo_Id, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.ProcessId, ProcessId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.StatusId, ReadyStatusId, StringComparison.OrdinalIgnoreCase));

            if (source == null)
            {
                throw new PdaWorkFlowActionException("动作执行前重新读取不到 Ready 工序，请重新扫描。");
            }

            source.StatusId = action.TargetStatusId.Trim();
            if (string.Equals(actionCode, "SCRAP", StringComparison.OrdinalIgnoreCase))
            {
                source.IsUnnormal = 1;
                source.ProcessComment = txtScrapReason.Text.Trim();
            }

            return ModuleWorkFlow.business.PartProcess.UpdatePartProcessFromModifyEdit(
                new List<ModuleWorkFlow.Model.PartPartProcessInfo> { source });
        }

        private XHSPartPartProcessInfo LoadCurrentReadyProcess()
        {
            string partNoId = (hidPartNoId.Value ?? string.Empty).Trim();
            if (partNoId.Length == 0) return null;

            List<XHSPartPartProcessInfo> processes =
                new XHS.BLL.XHSPartPartProcess()
                    .GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
                        partNoId,
                        ProcessId,
                        ReadyStatusId);
            if (processes == null || processes.Count != 1) return null;

            string expectedId = hidPartProcessId.Value.Trim();
            if (expectedId.Length > 0 && (!processes[0].Id.HasValue || processes[0].Id.Value.ToString() != expectedId))
            {
                return null;
            }

            return processes[0];
        }

        private void RebindAfterAction(string partNoId)
        {
            List<XHSPartPartProcessInfo> processes =
                new XHS.BLL.XHSPartPartProcess().GetPartProcessesByPartNoId(partNoId)
                ?? new List<XHSPartPartProcessInfo>();
            BindProcesses(processes);
            hidPartNoId.Value = string.Empty;
            hidPartProcessId.Value = string.Empty;
            SetCurrentLabels(null);
            labScanState.Text = "动作完成，请扫描下一个 QRCode";
            FocusScan();
        }

        private void BindActions()
        {
            if (Definition == null || Definition.Profile.Ui == null || Definition.Profile.Ui.ActionDialog == null)
            {
                repActions.DataSource = null;
            }
            else
            {
                repActions.DataSource = Definition.Profile.Ui.ActionDialog.Actions;
            }

            repActions.DataBind();
            if (Definition != null && Definition.Profile.Ui != null && Definition.Profile.Ui.ActionDialog != null)
            {
                labActionTitle.Text = Definition.Profile.Ui.ActionDialog.Title;
            }
        }

        private void BindProcesses(IList<XHSPartPartProcessInfo> processes)
        {
            gvPartProcesses.DataSource = processes;
            gvPartProcesses.DataBind();
        }

        private void SetCurrentLabels(XHSPartPartProcessInfo process)
        {
            labPartNoId.Text = process == null ? string.Empty : process.PartNo_Id;
            labModuleId.Text = process == null ? string.Empty : process.ModuleId;
            labProcessId.Text = process == null ? string.Empty : process.ProcessId;
            labStatusId.Text = process == null ? string.Empty : process.StatusId;
        }

        private void ClearCurrent()
        {
            hidPartNoId.Value = string.Empty;
            hidPartProcessId.Value = string.Empty;
            SetCurrentLabels(null);
            BindProcesses(new List<XHSPartPartProcessInfo>());
            pnlActionModal.Visible = false;
            txtScrapReason.Text = string.Empty;
            labScanState.Text = "等待扫描 QRCode";
        }

        private bool IsPdaPermissionAllowed()
        {
            return DefaultPDASub.IsPdaAccessAllowed(Context)
                && Definition != null
                && HasPermission(Definition.Profile.Permission.Read);
        }

        private bool HasPermission(string privilegeName)
        {
            if (Session != null && Session["isadmin"] is bool && (bool)Session["isadmin"])
            {
                return true;
            }

            IList privileges = Session == null ? null : Session["iprivate"] as IList;
            if (privileges == null || string.IsNullOrWhiteSpace(privilegeName) || Definition == null)
            {
                return false;
            }

            foreach (object privilege in privileges)
            {
                string menuId = Convert.ToString(GetPrivilegeMember(privilege, "menuid"));
                if (!string.Equals(menuId, Definition.Catalog.MenuId, StringComparison.OrdinalIgnoreCase)) continue;

                int value;
                return int.TryParse(
                    Convert.ToString(GetPrivilegeMember(privilege, privilegeName)),
                    out value) && value > 0;
            }

            return false;
        }

        private static object GetPrivilegeMember(object privilege, string memberName)
        {
            if (privilege == null) return null;
            Type type = privilege.GetType();
            PropertyInfo property = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(item => string.Equals(item.Name, memberName, StringComparison.OrdinalIgnoreCase));
            if (property != null) return property.GetValue(privilege, null);

            FieldInfo field = type.GetFields(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(item => string.Equals(item.Name, memberName, StringComparison.OrdinalIgnoreCase));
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
            string url = loginUrl + "?ReturnUrl=" + Server.UrlEncode(returnUrl);
            if (!string.IsNullOrWhiteSpace(message))
            {
                url += "&LoginMessage=NoPermission&PermissionName=" + Server.UrlEncode(message);
            }

            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static string ResolvePartNoId(string rawCode)
        {
            return (rawCode ?? string.Empty).Trim();
        }

        private static bool Requires(PdaActionDefinition action, string requirement)
        {
            return action.Requires != null
                && action.Requires.Any(item => string.Equals(item, requirement, StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeScan(string value)
        {
            return (value ?? string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
        }

        private void ShowMessage(string message, bool success)
        {
            labMessage.Text = message ?? string.Empty;
            labMessage.CssClass = success
                ? "workflow-status workflow-ok"
                : "workflow-status workflow-error";
        }

        private void FocusScan()
        {
            if (Page == null) return;
            ScriptManager scriptManager = ScriptManager.GetCurrent(Page);
            if (scriptManager != null)
            {
                ScriptManager.RegisterStartupScript(
                    this,
                    GetType(),
                    "focusWorkflowScan",
                    "setTimeout(function(){var e=document.getElementById('" + txtQRCode.ClientID + "');if(e){e.focus();try{e.select()}catch(x){}}},40);",
                    true);
            }
        }
    }
}
