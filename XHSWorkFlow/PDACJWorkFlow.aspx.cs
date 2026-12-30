using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web.UI;
using System.Web.UI.WebControls;
using ModuleWorkFlow.Model;
using XHS.Model;

namespace ModuleWorkFlow
{
    /// <summary>
    /// 工序质量判定 PDA 页面。
    /// 页面采用传统 Web Forms 方式：后台查询、直接绑定 GridView、直接处理按钮事件。
    /// </summary>
    public partial class PDACJWorkFlow : Page
    {
        private const string MenuId = "D01";
        private const string ReadPrivilege = "PQUERY";
        private const string WritePrivilege = "PEDIT";
        private const string ProcessId = "QMJCPD";
        private const string ReplacementFirstProcessName = "气密检查";
        private const string ReplacementReadyStatusName = "就绪";
        private const string ReadyStatusId = "Ready";
        private const string ImplementationStatusId = "Implementation";
        private const string RejectedStatusId = "Reject";
        private const string RecheckActionCode = "RECHECK";
        private const string ScrapActionCode = "SCRAP";
        private const string PackActionCode = "PACK";

        [Serializable]
        private sealed class ProcessGridRow
        {
            public int RowNumber { get; set; }
            public string Customer { get; set; }
            public string PartNo_Id { get; set; }
            public string ScannedCode { get; set; }
            public string ReplaceQRCode { get; set; }
            public int ProcessNo { get; set; }
            public int PLCProcessNo { get; set; }
            public string ActionCode { get; set; }
            public string ExpectedId { get; set; }
        }

        private List<ProcessGridRow> GridRows
        {
            get
            {
                return ViewState["PDACJWorkFlow.GridRows"] as List<ProcessGridRow>
                    ?? new List<ProcessGridRow>();
            }
            set
            {
                ViewState["PDACJWorkFlow.GridRows"] = value;
            }
        }

        protected override void OnPreInit(EventArgs e)
        {
            if (Master is DefaultPDASub)
            {
                ((DefaultPDASub)Master).PageTitle = "工序质量判定 PDA";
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

            try
            {
                XHS.BLL.XHSPartPartProcess PartPartProcess = new XHS.BLL.XHSPartPartProcess();
                List<XHSPartPartProcessInfo> readyProcesses =
                    PartPartProcess.GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
                        scannedCode,
                        ProcessId,
                        ReadyStatusId);

                if (readyProcesses == null || readyProcesses.Count == 0)
                {
                    ClearCurrent(false);
                    ShowMessage("没有找到对应的待判工序！", false);
                    return;
                }

                if (readyProcesses.Count != 1)
                {
                    ClearCurrent(false);
                    ShowMessage("当前 QRCode 匹配到多条待判工序，请联系管理员确认。", false);
                    return;
                }

                XHSPartPartProcessInfo current = readyProcesses[0];
                int plcProcessNo = GetPreviousProcessNo(
                    PartPartProcess,
                    current.PartNo_Id,
                    current.ProcessOrder);
                if (rows.Any(item => string.Equals(
                    NormalizeScan(item.PartNo_Id),
                    NormalizeScan(current.PartNo_Id),
                    StringComparison.OrdinalIgnoreCase)))
                {
                    ShowMessage("该 QRCode 已经扫入，请勿重复扫描。", false);
                    return;
                }

                rows.Add(new ProcessGridRow
                {
                    RowNumber = rows.Count + 1,
                    Customer = GetCustomerName(current.ModuleId),
                    PartNo_Id = current.PartNo_Id,
                    ScannedCode = scannedCode,
                    ReplaceQRCode = current.RelationPartNoId,
                    ProcessNo = current.ProcessNo ?? 0,
                    PLCProcessNo = plcProcessNo,
                    ActionCode = RecheckActionCode,
                    ExpectedId = Convert.ToString(current.Id)
                });
                GridRows = rows;
                BindProcessGrid(rows);
                hidPartNoId.Value = NormalizeScan(current.PartNo_Id);
                hidPartProcessId.Value = Convert.ToString(current.Id);
                hidScannedCode.Value = scannedCode;

                labModalMessage.Text = "请选择处理动作";
                labModalMessage.Visible = true;
                pnlActionModal.Visible = true;
                btnSave.Visible = true;
                btnCancel.Visible = true;
                labScanState.Text = "请选择操作并点击保存";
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

            if (rows.Any(item => string.IsNullOrWhiteSpace(item.ActionCode)))
            {
                pnlActionModal.Visible = true;
                labModalMessage.Text = "请选择处理动作后再保存";
                ShowMessage("请选择操作后再保存。", false);
                return;
            }

            try
            {
                if (!HasPermission(WritePrivilege))
                {
                    throw new InvalidOperationException("没有执行当前动作的权限。");
                }

                foreach (ProcessGridRow row in rows)
                {
                    SaveProcessRow(row);
                }

                GridRows = new List<ProcessGridRow>();
                ClearCurrent();
                labScanState.Text = "保存完成，请扫描下一个 QRCode";
                ShowMessage("保存成功，共处理 " + rows.Count + " 条工序。", true);
                txtQRCode.Focus();
            }
            catch (Exception ex)
            {
                Utility.Log.WriteLog("PDACJWorkFlow.log", "批量动作处理异常：" + ex);
                GridRows = rows;
                BindProcessGrid(rows);
                btnSave.Visible = true;
                btnCancel.Visible = true;
                pnlActionModal.Visible = false;
                labScanState.Text = "保存失败，请修改后重试";
                ShowMessage(ex.Message, false);
            }
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            GridRows = new List<ProcessGridRow>();
            BindProcessGrid(GridRows);
            hidPartNoId.Value = string.Empty;
            hidPartProcessId.Value = string.Empty;
            hidScannedCode.Value = string.Empty;
            pnlActionModal.Visible = false;
            labModalMessage.Visible = false;
            btnSave.Visible = false;
            btnCancel.Visible = false;
            labScanState.Text = "等待扫描 QRCode";
            labMessage.Visible = false;
            txtQRCode.Focus();
        }

        protected void gvPartProcesses_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            DropDownList action = e.Row.FindControl("ddlAction") as DropDownList;
            if (action == null)
            {
                return;
            }

            ApplyActionColor(action, action.SelectedValue);
        }

        protected void ModalAction_Click(object sender, EventArgs e)
        {
            Button button = sender as Button;
            string actionCode = button == null
                ? string.Empty
                : Convert.ToString(button.CommandName).Trim().ToUpperInvariant();

            if (actionCode != RecheckActionCode
                && actionCode != ScrapActionCode
                && actionCode != PackActionCode)
            {
                ShowMessage("请选择有效的处理动作。", false);
                return;
            }

            List<ProcessGridRow> rows = CaptureGridRows();
            if (rows.Count == 0)
            {
                ShowMessage("请先扫描 QRCode。", false);
                return;
            }

            rows[rows.Count - 1].ActionCode = actionCode;
            GridRows = rows;
            BindProcessGrid(rows);
            pnlActionModal.Visible = false;
            labModalMessage.Visible = false;
            btnSave.Visible = true;
            btnCancel.Visible = true;
            labScanState.Text = "已选择" + GetActionText(actionCode) + "，请点击保存";
            labMessage.Visible = false;
            txtQRCode.Focus();
        }

        private static void ApplyActionColor(DropDownList action, string actionCode)
        {
            string color;
            switch ((actionCode ?? string.Empty).Trim().ToUpperInvariant())
            {
                case ScrapActionCode:
                    color = "#F44336";
                    break;
                case PackActionCode:
                    color = "#2196F3";
                    break;
                default:
                    color = "#4CAF50";
                    break;
            }

            action.Style["background-color"] = color;
            action.Style["color"] = "#FFFFFF";
        }

        private void SaveProcessRow(ProcessGridRow row)
        {
            if (row == null || string.IsNullOrWhiteSpace(row.ActionCode))
            {
                throw new InvalidOperationException("存在未选择操作的工序。");
            }

            string actionCode = row.ActionCode.Trim().ToUpperInvariant();
            if (actionCode != RecheckActionCode
                && actionCode != ScrapActionCode
                && actionCode != PackActionCode)
            {
                throw new InvalidOperationException("当前页面不允许该动作。");
            }

            string partNoId = NormalizeScan(row.PartNo_Id);
            string expectedId = NormalizeScan(row.ExpectedId);
            if (partNoId.Length == 0 || expectedId.Length == 0)
            {
                throw new InvalidOperationException("当前工序信息已失效，请重新扫描。");
            }

            XHS.BLL.XHSPartPartProcess PartPartProcess = new XHS.BLL.XHSPartPartProcess();
            List<XHSPartPartProcessInfo> readyProcesses =
                PartPartProcess.GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
                    partNoId,
                    ProcessId,
                    ReadyStatusId);
            if (readyProcesses == null || readyProcesses.Count != 1)
            {
                throw new InvalidOperationException("当前工序已经变化，请重新扫描。");
            }

            XHSPartPartProcessInfo ready = readyProcesses[0];
            if (!string.Equals(Convert.ToString(ready.Id), expectedId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("当前工序记录已经变化，请重新扫描。");
            }

            List<PartPartProcessInfo> processes = PartPartProcess.GetPartProcessInfoListByPartNoId(partNoId);
            PartPartProcessInfo current = processes.FirstOrDefault(item =>
                item != null
                && item.ProcessNo == ready.ProcessNo
                && string.Equals(item.ProcessId, ProcessId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.StatusId, ReadyStatusId, StringComparison.OrdinalIgnoreCase));
            if (current == null)
            {
                throw new InvalidOperationException("未找到对应的完整工序资料，未执行动作。");
            }

            string replacementQRCode = NormalizeScan(row.ReplaceQRCode);
            if (replacementQRCode.Length > 0
                && string.Equals(replacementQRCode, partNoId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("替换QRCode不能与当前QRCode相同。");
            }
            ValidateReplacementQRCode(
                PartPartProcess,
                replacementQRCode,
                current.PartNo);

            IList batchSource = new ArrayList();
            XHS.BLL.PLCResult plcResult = new XHS.BLL.PLCResult();
            switch (actionCode)
            {
                case RecheckActionCode:
                    List<PartPartProcessInfo> recheckSource =
                        PartPartProcess.GetPartProcessInfoListFromProcessNo(
                            partNoId, current.ProcessNo);
                    ProcessRecheckSource(recheckSource, current.ProcessNo);
                    batchSource.Add(PartPartProcess.UpdatePartProcessFromModifyEdit(recheckSource));
                    break;
                case ScrapActionCode:
                    current.StatusId = RejectedStatusId;
                    batchSource.Add(PartPartProcess.UpdatePartProcessFromModifyEdit(
                        new List<PartPartProcessInfo> { current }));
                    batchSource.Add(PartPartProcess.updateDiscount(partNoId));
                    break;
                case PackActionCode:
                    PartPartProcessInfo nextProcess = processes
                        .Where(item => item != null
                            && item.ProcessOrder > current.ProcessOrder)
                        .OrderBy(item => item.ProcessOrder)
                        .ThenBy(item => item.ProcessNo)
                        .FirstOrDefault();
                    if (nextProcess == null)
                    {
                        throw new InvalidOperationException("未找到装箱对应的下一道工序。");
                    }

                    current.StatusId = ImplementationStatusId;
                    nextProcess.StatusId = ReadyStatusId;
                    batchSource.Add(PartPartProcess.UpdatePartProcessFromModifyEdit(
                        new List<PartPartProcessInfo> { current, nextProcess }));
                    break;
            }

            batchSource.Add(plcResult.UpdateDealtMethod(
                row.PLCProcessNo,
                GetActionText(actionCode)));

            ModuleWorkFlow.BLL.Schedule schedule = new ModuleWorkFlow.BLL.Schedule();
            if (!schedule.SaveSchedule(batchSource))
            {
                throw new InvalidOperationException("没有更新到工序记录，可能已被其他人处理。");
            }

            if (replacementQRCode.Length > 0
                && !PartPartProcess.updateQRCode(partNoId, replacementQRCode))
            {
                throw new InvalidOperationException("替换QRCode保存失败。");
            }
        }

        private static void ProcessRecheckSource(
            List<PartPartProcessInfo> processes,
            int currentProcessNo)
        {
            if (processes == null || processes.Count == 0)
            {
                throw new InvalidOperationException("未找到重新检测的工序资料。");
            }

            PartPartProcessInfo current = processes.FirstOrDefault(item =>
                item != null && item.ProcessNo == currentProcessNo);
            if (current == null)
            {
                throw new InvalidOperationException("未找到当前重新检测的工序资料。");
            }

            current.StatusId = ImplementationStatusId;

            PartPartProcessInfo originalNext = processes
                .Where(item => item != null && item.ProcessOrder > current.ProcessOrder)
                .OrderBy(item => item.ProcessOrder)
                .ThenBy(item => item.ProcessNo)
                .FirstOrDefault();

            foreach (PartPartProcessInfo process in processes
                .Where(item => item != null && item.ProcessOrder > current.ProcessOrder)
                .OrderByDescending(item => item.ProcessOrder)
                .ThenByDescending(item => item.ProcessNo))
            {
                process.ProcessOrder += 1;
                if (ReferenceEquals(process, originalNext))
                {
                    process.StatusId = "Pending";
                }
            }

            PartPartProcessInfo recheck = CloneProcess(originalNext ?? current);
            recheck.ProcessNo = 0;
            recheck.ProcessId = "QMJC";
            recheck.ProcessOrder = current.ProcessOrder + 1;
            recheck.StatusId = ReadyStatusId;
            processes.Add(recheck);
        }

        private static int GetPreviousProcessNo(
            XHS.BLL.XHSPartPartProcess partPartProcess,
            string partNoId,
            int? processOrder)
        {
            if (partPartProcess == null || string.IsNullOrWhiteSpace(partNoId)
                || !processOrder.HasValue)
            {
                return 0;
            }

            int previousProcessOrder = processOrder.Value - 1;
            XHSPartPartProcessInfo previous =
                (partPartProcess.GetPartProcessesByPartNoId(partNoId)
                    ?? new List<XHSPartPartProcessInfo>())
                .Where(item => item != null
                    && item.ProcessOrder == previousProcessOrder
                    && item.ProcessNo.HasValue)
                .OrderBy(item => item.ProcessNo.Value)
                .FirstOrDefault();

            return previous == null ? 0 : previous.ProcessNo.Value;
        }

        private static PartPartProcessInfo CloneProcess(PartPartProcessInfo source)
        {
            return new PartPartProcessInfo
            {
                ModuleId = source.ModuleId,
                PartNo = source.PartNo,
                PartNo_Id = source.PartNo_Id,
                ProcessId = source.ProcessId,
                ProcessNeedMinutes = source.ProcessNeedMinutes,
                Priority = source.Priority,
                StartDate = source.StartDate,
                SelfStartDate = source.SelfStartDate,
                SelfEndDate = source.SelfEndDate,
                isConfirm = source.isConfirm,
                ProcessComment = source.ProcessComment,
                ProcessMachineId = source.ProcessMachineId,
                IsUnnormal = source.IsUnnormal,
                UnNormalReasonsId = source.UnNormalReasonsId,
                DepartMentId = source.DepartMentId,
                NeedProduct = source.NeedProduct,
                CustomerProcessId = source.CustomerProcessId,
                RelationPartNo = source.RelationPartNo,
                RelationPartNoId = source.RelationPartNoId,
                SameProcessNo = source.SameProcessNo,
                Ispcnc = source.Ispcnc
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

        private string GetReplacementQRCode()
        {
            if (Request != null && Request.Form != null)
            {
                string key = Request.Form.AllKeys.FirstOrDefault(item =>
                    !string.IsNullOrWhiteSpace(item)
                    && item.EndsWith("$txtReplaceQRCode", StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(key))
                {
                    return NormalizeScan(Request.Form[key]);
                }
            }

            if (gvPartProcesses.Rows.Count == 0) return string.Empty;
            TextBox input = gvPartProcesses.Rows[0].FindControl("txtReplaceQRCode") as TextBox;
            return NormalizeScan(input == null ? string.Empty : input.Text);
        }

        private List<ProcessGridRow> CaptureGridRows()
        {
            List<ProcessGridRow> rows = GridRows ?? new List<ProcessGridRow>();
            List<string> replacementValues = GetPostedGridValues("txtReplaceQRCode");
            List<string> actionValues = GetPostedGridValues("ddlAction");

            for (int index = 0; index < rows.Count; index++)
            {
                if (index < replacementValues.Count)
                {
                    rows[index].ReplaceQRCode = replacementValues[index];
                }
                if (index < actionValues.Count)
                {
                    rows[index].ActionCode = actionValues[index].ToUpperInvariant();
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
                    && item.EndsWith("$" + controlSuffix, StringComparison.OrdinalIgnoreCase))
                .Select(item => NormalizeScan(Request.Form[item]))
                .ToList();
        }

        private static void ValidateReplacementQRCode(
            XHS.BLL.XHSPartPartProcess PartPartProcess,
            string replacementQRCode,
            string expectedPartNo)
        {
            if (replacementQRCode.Length == 0) return;

            List<XHSPartPartProcessInfo> replacementProcesses =
                PartPartProcess.GetPartProcessesByPartNoId(replacementQRCode);
            XHSPartPartProcessInfo firstProcess = (replacementProcesses
                    ?? new List<XHSPartPartProcessInfo>())
                .Where(item => item != null)
                .OrderBy(item => item.ProcessOrder ?? int.MaxValue)
                .ThenBy(item => item.Id ?? int.MaxValue)
                .FirstOrDefault();

            if (firstProcess == null)
            {
                throw new InvalidOperationException(
                    "替换序列码不存在，不能执行替换。 ");
            }

            if (!string.Equals(firstProcess.ProcessName, ReplacementFirstProcessName,
                    StringComparison.OrdinalIgnoreCase)
                || !string.Equals(firstProcess.StatusName, ReplacementReadyStatusName,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "替换序列码的第一道工序必须是气密检查且状态为就绪，当前不符合条件。 ");
            }

            if (!string.Equals(
                    NormalizeScan(firstProcess.PartNo),
                    NormalizeScan(expectedPartNo),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "替换QRCode的品号必须与被替换QRCode的品号相同。 ");
            }
        }

        private void ClearCurrent(bool clearGrid = true)
        {
            hidPartNoId.Value = string.Empty;
            hidPartProcessId.Value = string.Empty;
            hidScannedCode.Value = string.Empty;
            btnSave.Visible = false;
            pnlActionModal.Visible = false;
            labModalMessage.Visible = false;
            labScanState.Text = "等待扫描 QRCode";
            if (clearGrid)
            {
                GridRows = new List<ProcessGridRow>();
                gvPartProcesses.DataSource = new List<ProcessGridRow>();
                gvPartProcesses.DataBind();
            }
        }

        private string GetPostedValue(string controlSuffix)
        {
            if (Request == null || Request.Form == null) return string.Empty;
            string key = Request.Form.AllKeys.FirstOrDefault(item =>
                !string.IsNullOrWhiteSpace(item)
                && item.EndsWith("$" + controlSuffix, StringComparison.OrdinalIgnoreCase));
            return key == null ? string.Empty : NormalizeScan(Request.Form[key]);
        }

        private static string GetActionText(string actionCode)
        {
            switch (actionCode)
            {
                case RecheckActionCode: return "重检";
                case ScrapActionCode: return "报废";
                case PackActionCode: return "装箱";
                default: return actionCode ?? string.Empty;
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
            if (Session != null && Session["isadmin"] is bool && (bool)Session["isadmin"])
            {
                return true;
            }

            IList privileges = Session == null ? null : Session["iprivate"] as IList;
            if (privileges == null || string.IsNullOrWhiteSpace(privilegeName))
            {
                return false;
            }

            foreach (object privilege in privileges)
            {
                string privilegeMenuId = Convert.ToString(GetPrivilegeMember(privilege, "menuid"));
                if (!string.Equals(privilegeMenuId, MenuId, StringComparison.OrdinalIgnoreCase)) continue;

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
