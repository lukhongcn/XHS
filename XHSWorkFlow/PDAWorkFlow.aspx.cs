using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;
using BLL;
using XHS.Model;

namespace ModuleWorkFlow
{
    /// <summary>
    /// PDA 扫描流程页面。
    /// 第一步扫描标签二维码，第二步扫描 partno_id，完成数量后保存。
    /// </summary>
    public partial class PDAWorkFlow : Page
    {
        private const string MenuId = "D01";
        private const string ReadPrivilege = "PQUERY";
        private const string WritePrivilege = "PEDIT";
        private const string PermissionName = "PDA扫描流程";
        private const string FlowCode = "PACKING_PDA_PART_QTY";
        private const string ContextKey = "PDAWorkFlow.ScanContext";
        private const string FlowJsonPath = "~/Json/Pda/PDAWorkFlow.json";

        private sealed class FlowJsonConfig
        {
            public string FlowCode { get; set; }
            public string ProcessId { get; set; }
            public List<string> StepNames { get; set; }
        }

        [Serializable]
        private sealed class ScanRow
        {
            public int RowNumber { get; set; }
            public string PartNo_Id { get; set; }
            public string ReplaceQRCode { get; set; }
            public int ProcessNo { get; set; }
        }

        [Serializable]
        private sealed class HeaderInfo
        {
            public string PartNo { get; set; }
            public string BatchNo { get; set; }
            public int Quantity { get; set; }
        }

        [Serializable]
        private sealed class ScanContext
        {
            public string BindingTaskId { get; set; }
            public int FlowId { get; set; }
            public int CurrentStepIndex { get; set; }
            public string HeaderRaw { get; set; }
            public string PartNo { get; set; }
            public string BatchNo { get; set; }
            public int PackageQty { get; set; }
            public List<ScanFlowStepInfo> Steps { get; set; }
            public List<ScanRow> Rows { get; set; }
            public List<ScanFlowScanRecordInfo> Records { get; set; }
        }

        private ScanContext Current
        {
            get
            {
                ScanContext context = Session[ContextKey] as ScanContext;
                if (context == null)
                {
                    context = NewContext();
                    Session[ContextKey] = context;
                }

                return context;
            }
        }

        protected override void OnPreInit(EventArgs e)
        {
            if (!IsLoggedIn())
            {
                RedirectToLogin(string.Empty);
                return;
            }

            if (!HasPermission(ReadPrivilege))
            {
                RedirectToLogin("没有访问当前 PDA 扫描流程的权限。");
                return;
            }

            if (Master is DefaultPDASub)
            {
                ((DefaultPDASub)Master).PageTitle = "PDA扫描流程";
            }

            base.OnPreInit(e);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Page_Load(this, e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ResetContext();
                if (InitializeFlow())
                {
                    ShowMessage("请扫描标签二维码。", true);
                }
            }
            else if (Current.Steps == null || Current.Steps.Count < 2)
            {
                InitializeFlow();
            }

            BindPage();
        }

        protected void txtQRCode_TextChanged(object sender, EventArgs e)
        {
            string rawCode = NormalizeScan(txtQRCode.Text);
            txtQRCode.Text = string.Empty;
            if (rawCode.Length == 0)
            {
                ShowMessage("请扫描二维码。", false);
                return;
            }

            ScanContext context = Current;
            ScanFlowStepInfo step = GetCurrentStep(context);
            if (step == null)
            {
                ShowMessage("扫描流程没有配置有效步骤。", false);
                return;
            }

            try
            {
                if (string.Equals(step.StepCode, "PACKAGE_HEADER", StringComparison.OrdinalIgnoreCase))
                {
                    ProcessHeaderScan(context, step, rawCode);
                }
                else if (string.Equals(step.StepCode, "PARTNO_ID", StringComparison.OrdinalIgnoreCase))
                {
                    ProcessPartNoIdScan(context, step, rawCode);
                }
                else
                {
                    throw new InvalidOperationException("不支持的扫描步骤：" + step.StepCode);
                }
            }
            catch (Exception ex)
            {
                ShowMessage(ex.Message, false);
            }

            BindPage();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            ScanContext context = Current;
            CaptureGridRows(context);

            if (context.PackageQty <= 0 || context.Rows == null
                || context.Rows.Count != context.PackageQty)
            {
                ShowMessage("扫描数量未达到标签数量，不能保存。", false);
                return;
            }

            try
            {
                if (!HasPermission(WritePrivilege))
                {
                    throw new InvalidOperationException("没有保存当前 PDA 数据的权限。");
                }

                SaveQRCodeReplacements(context);
                string saveMessage = new ScanFlowScanRecord().SaveRecords(context.Records);
                if (!string.IsNullOrWhiteSpace(saveMessage))
                {
                    throw new InvalidOperationException(saveMessage);
                }

                XHS.BLL.XHSPartPartProcess partProcess =
                    new XHS.BLL.XHSPartPartProcess();
                foreach (ScanRow row in context.Rows)
                {
                    string qrCode = NormalizeScan(row.ReplaceQRCode);
                    if (qrCode.Length == 0)
                    {
                        qrCode = NormalizeScan(row.PartNo_Id);
                    }

                    if (!partProcess.UpdateStatusByPartNoIdAndProcessNo(
                        qrCode,
                        row.ProcessNo,
                        "Ready",
                        "Implementation"))
                    {
                        throw new InvalidOperationException(
                            "更新二维码工序状态失败：" + qrCode);
                    }
                }

                ResetContext();
                InitializeFlow();
                ShowMessage("保存成功，请扫描下一张标签二维码。", true);
            }
            catch (Exception ex)
            {
                Utility.Log.WriteLog("PDAWorkFlow.log", "扫描流程保存异常：" + ex);
                ShowMessage(ex.Message, false);
            }

            BindPage();
        }

        protected void btnUnbind_Click(object sender, EventArgs e)
        {
            ScanContext context = Current;
            if (context.PackageQty <= 0 && (context.Rows == null || context.Rows.Count == 0))
            {
                ShowMessage("当前没有可解除的绑定。", false);
                return;
            }

            ResetContext();
            if (InitializeFlow())
            {
                ShowMessage("已解除当前绑定，请重新扫描标签二维码。", true);
            }

            BindPage();
        }

        private void ProcessHeaderScan(
            ScanContext context,
            ScanFlowStepInfo step,
            string rawCode)
        {
            HeaderInfo header = ParseHeader(rawCode);
            if (header == null)
            {
                throw new InvalidOperationException(
                    "标签二维码格式无效，应为：品号+YYMMDD+数量。请确认品号主数据和条码内容。 ");
            }

            context.HeaderRaw = rawCode;
            context.PartNo = header.PartNo;
            context.BatchNo = header.BatchNo;
            context.PackageQty = header.Quantity;
            context.Rows = new List<ScanRow>();
            context.Records = new List<ScanFlowScanRecordInfo>();
            AddScanRecord(context, step, rawCode, 1, "PACKING_HEADER");
            context.CurrentStepIndex = Math.Min(
                context.CurrentStepIndex + 1,
                context.Steps.Count - 1);
            ShowMessage(
                "标签解析成功：品号 " + header.PartNo
                    + "，批号 " + header.BatchNo
                    + "，数量 " + header.Quantity
                    + "。请继续扫描 partno_id。",
                true);
        }

        private void ProcessPartNoIdScan(
            ScanContext context,
            ScanFlowStepInfo step,
            string rawCode)
        {
            if (context.PackageQty <= 0 || string.IsNullOrWhiteSpace(context.PartNo))
            {
                throw new InvalidOperationException("请先扫描标签二维码。");
            }

            if (context.Rows.Count >= context.PackageQty)
            {
                throw new InvalidOperationException("扫描数量已经达到标签数量，请点击保存。");
            }

            if (context.Rows.Any(item => string.Equals(
                NormalizeScan(item.PartNo_Id), rawCode,
                StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("该 partno_id 已经扫描，请勿重复扫描。");
            }

            List<XHSPartPartProcessInfo> processes =
                new XHS.BLL.XHSPartPartProcess().GetPartProcessesByPartNoId(rawCode);
            if (processes == null || processes.Count == 0)
            {
                throw new InvalidOperationException("未找到该 partno_id 对应的工序资料：" + rawCode);
            }

            FlowJsonConfig flowConfig = LoadFlowJsonConfig();
            XHSPartPartProcessInfo matched = processes.FirstOrDefault(item =>
                item != null && string.Equals(
                    NormalizeScan(item.PartNo),
                    NormalizeScan(context.PartNo),
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(
                    NormalizeScan(item.ProcessId),
                    NormalizeScan(flowConfig.ProcessId),
                    StringComparison.OrdinalIgnoreCase)
                && string.Equals(
                    NormalizeScan(item.StatusId),
                    "Ready",
                    StringComparison.OrdinalIgnoreCase));
            if (matched == null)
            {
                throw new InvalidOperationException(
                    rawCode + " 对应的装箱工序不是就绪，或品号与标签品号不一致。");
            }

            context.Rows.Add(new ScanRow
            {
                RowNumber = context.Rows.Count + 1,
                PartNo_Id = rawCode,
                ProcessNo = matched.ProcessNo ?? 0,
                ReplaceQRCode = string.Empty
            });
            AddScanRecord(context, step, rawCode, context.Rows.Count, "PARTNO_ID");

            if (context.Rows.Count == context.PackageQty)
            {
                ShowMessage("扫描数量已完成，请检查替换QRCode后点击保存。", true);
            }
            else
            {
                ShowMessage(
                    "已扫描 " + context.Rows.Count + " / " + context.PackageQty
                        + "，请继续扫描 partno_id。",
                    true);
            }
        }

        private void SaveQRCodeReplacements(ScanContext context)
        {
            XHS.BLL.XHSPartPartProcess partPartProcess =
                new XHS.BLL.XHSPartPartProcess();
            HashSet<string> replacementCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ScanRow row in context.Rows)
            {
                string currentQRCode = NormalizeScan(row.PartNo_Id);
                string replacementQRCode = NormalizeScan(row.ReplaceQRCode);
                if (replacementQRCode.Length == 0)
                {
                    continue;
                }

                if (string.Equals(currentQRCode, replacementQRCode,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("替换QRCode不能与当前QRCode相同：" + currentQRCode);
                }

                if (!replacementCodes.Add(replacementQRCode))
                {
                    throw new InvalidOperationException("替换QRCode不能重复：" + replacementQRCode);
                }

                List<XHSPartPartProcessInfo> replacementProcesses =
                    partPartProcess.GetPartProcessesByPartNoId(replacementQRCode);
                if (replacementProcesses == null || replacementProcesses.Count == 0)
                {
                    throw new InvalidOperationException("替换QRCode不存在：" + replacementQRCode);
                }

                ValidateReplacementQRCode(
                    partPartProcess,
                    currentQRCode,
                    replacementQRCode,
                    context.PartNo,
                    replacementProcesses);

                if (!partPartProcess.updateQRCode(currentQRCode, replacementQRCode))
                {
                    throw new InvalidOperationException("替换QRCode保存失败：" + replacementQRCode);
                }
            }
        }

        private static void ValidateReplacementQRCode(
            XHS.BLL.XHSPartPartProcess partPartProcess,
            string currentQRCode,
            string replacementQRCode,
            string expectedPartNo,
            List<XHSPartPartProcessInfo> replacementProcesses)
        {
            List<XHSPartPartProcessInfo> currentProcesses =
                partPartProcess.GetPartProcessesByPartNoId(currentQRCode)
                ?? new List<XHSPartPartProcessInfo>();

            XHSPartPartProcessInfo replacementFirst = replacementProcesses
                .Where(item => item != null)
                .OrderBy(item => item.ProcessOrder ?? int.MaxValue)
                .ThenBy(item => item.Id ?? int.MaxValue)
                .FirstOrDefault();
            if (replacementFirst == null
                || !string.Equals(
                    NormalizeScan(replacementFirst.StatusId),
                    "Ready",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "替换QRCode的第一道工序不是就绪：" + replacementQRCode);
            }

            if (!string.Equals(
                    NormalizeScan(replacementFirst.PartNo),
                    NormalizeScan(expectedPartNo),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "替换QRCode的品号与被替换QRCode的品号不一致：" + replacementQRCode);
            }

            XHSPartPartProcessInfo currentPacking = currentProcesses.FirstOrDefault(item =>
                item != null
                && string.Equals(NormalizeScan(item.ProcessId), "ZX", StringComparison.OrdinalIgnoreCase));
            XHSPartPartProcessInfo replacementPacking = replacementProcesses.FirstOrDefault(item =>
                item != null
                && string.Equals(NormalizeScan(item.ProcessId), "ZX", StringComparison.OrdinalIgnoreCase));
            if (currentPacking == null || replacementPacking == null
                || !currentPacking.ProcessOrder.HasValue
                || !replacementPacking.ProcessOrder.HasValue
                || currentPacking.ProcessOrder.Value != replacementPacking.ProcessOrder.Value)
            {
                throw new InvalidOperationException(
                    "替换QRCode的装箱工序顺序与被替换QRCode不一致：" + replacementQRCode);
            }
        }

        private static HeaderInfo ParseHeader(string rawCode)
        {
            string raw = NormalizeScan(rawCode);
            PartInfo parsed = new XHS.BLL.FactoryBarcodeParser().ParseCustomerBarcode(
                raw,
                "FZXHS",
                "GSFactory",
                "PDAWorkFlow包装标签-4种品号");
            if (parsed == null)
            {
                throw new InvalidOperationException(
                    "标签二维码未匹配规则 PDAWorkFlow包装标签-4种品号，请确认当前运行项目使用的是最新 XHS.BLL。 ");
            }

            if (string.IsNullOrWhiteSpace(parsed.MaterialNo)
                || string.IsNullOrWhiteSpace(parsed.BatchNo)
                || parsed.BatchNo.Length != 6
                || parsed.Qty <= 0
                || parsed.Qty != decimal.Truncate(parsed.Qty))
            {
                throw new InvalidOperationException(
                    "标签二维码已匹配规则，但品号、批号或数量字段无效。 ");
            }

            DateTime batchDate;
            int quantity;
            if (!DateTime.TryParseExact(
                    parsed.BatchNo,
                    "yyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out batchDate)
                || !int.TryParse(
                    parsed.Qty.ToString("0", CultureInfo.InvariantCulture),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out quantity)
                || quantity <= 0)
            {
                throw new InvalidOperationException(
                    "标签二维码批号或数量格式无效，批号应为 YYMMDD。 ");
            }

            if (new XHS.BLL.PartMaster().GetPartMasterByJHSPartNo(parsed.MaterialNo) == null)
            {
                throw new InvalidOperationException(
                    "标签二维码品号未找到主数据：" + parsed.MaterialNo);
            }

            return new HeaderInfo
            {
                PartNo = parsed.MaterialNo,
                BatchNo = parsed.BatchNo,
                Quantity = quantity
            };
        }

        private void AddScanRecord(
            ScanContext context,
            ScanFlowStepInfo step,
            string rawCode,
            int seqNo,
            string barcodeType)
        {
            context.Records.Add(new ScanFlowScanRecordInfo
            {
                FlowId = context.FlowId,
                FlowCode = FlowCode,
                BindingTaskId = context.BindingTaskId,
                StepId = step.StepId,
                StepCode = step.StepCode,
                StepName = step.StepName,
                CustomerId = step.CustomerId,
                LabelType = step.LabelType,
                SeqNo = seqNo,
                ScanContent = rawCode,
                RuleName = step.RuleName,
                BarcodeType = barcodeType,
                Status = "已完成",
                ScanUser = Convert.ToString(Session["userid"]),
                DeviceInfo = Request.UserAgent,
                ClientIp = Request.UserHostAddress,
                ScanTime = DateTime.Now
            });
        }

        private bool InitializeFlow()
        {
            ScanContext context = Current;
            FlowJsonConfig config = LoadFlowJsonConfig();
            List<ScanFlowStepInfo> dbSteps = new ScanFlowStep()
                .GetStepsByFlowCode(config.FlowCode) ?? new List<ScanFlowStepInfo>();
            List<ScanFlowStepInfo> steps = new List<ScanFlowStepInfo>();

            foreach (string stepName in config.StepNames)
            {
                ScanFlowStepInfo step = dbSteps.FirstOrDefault(item =>
                    item != null
                    && string.Equals(item.StepName, stepName, StringComparison.OrdinalIgnoreCase));
                if (step != null)
                {
                    steps.Add(step);
                }
            }

            if (steps == null || steps.Count < 2)
            {
                ShowMessage("扫描流程没有配置完整步骤：" + FlowCode, false);
                return false;
            }

            context.FlowId = steps[0].FlowId ?? 0;
            context.Steps = steps;
            context.CurrentStepIndex = 0;
            return true;
        }

        private FlowJsonConfig LoadFlowJsonConfig()
        {
            string path = Server.MapPath(FlowJsonPath);
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                throw new InvalidOperationException("PDA 流程 JSON 不存在：" + FlowJsonPath);
            }

            FlowJsonConfig config = new JavaScriptSerializer()
                .Deserialize<FlowJsonConfig>(File.ReadAllText(path));
            if (config == null
                || !string.Equals(config.FlowCode, FlowCode, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(config.ProcessId)
                || config.StepNames == null
                || config.StepNames.Count == 0)
            {
                throw new InvalidOperationException("PDA 流程 JSON 配置无效：" + FlowJsonPath);
            }

            return config;
        }

        private void BindPage()
        {
            ScanContext context = Current;
            litPartNo.Text = Server.HtmlEncode(context.PartNo ?? string.Empty);
            litBatchNo.Text = Server.HtmlEncode(context.BatchNo ?? string.Empty);
            litPackageQty.Text = context.PackageQty > 0 ? context.PackageQty.ToString() : string.Empty;
            int scannedCount = context.Rows == null ? 0 : context.Rows.Count;
            litScannedQty.Text = scannedCount.ToString();
            hidPartScanCount.Value = scannedCount.ToString(CultureInfo.InvariantCulture);
            hidPackageQty.Value = context.PackageQty.ToString(CultureInfo.InvariantCulture);
            btnUnbind.Visible = context.PackageQty > 0 || scannedCount > 0;
            btnSave.Visible = context.PackageQty > 0;
            btnSave.Enabled = context.PackageQty > 0 && scannedCount == context.PackageQty;

            List<ScanRow> rows = context.Rows ?? new List<ScanRow>();
            gvPartProcesses.DataSource = rows.Select((item, index) =>
            {
                item.RowNumber = index + 1;
                return item;
            }).ToList();
            gvPartProcesses.DataBind();
        }

        private void CaptureGridRows(ScanContext context)
        {
            if (context.Rows == null) context.Rows = new List<ScanRow>();
            List<string> replacementValues = GetPostedGridValues("txtReplaceQRCode");
            for (int index = 0; index < context.Rows.Count; index++)
            {
                if (index < replacementValues.Count)
                {
                    context.Rows[index].ReplaceQRCode = replacementValues[index];
                }
            }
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

        private static ScanFlowStepInfo GetCurrentStep(ScanContext context)
        {
            return context != null && context.Steps != null
                && context.CurrentStepIndex >= 0
                && context.CurrentStepIndex < context.Steps.Count
                ? context.Steps[context.CurrentStepIndex]
                : null;
        }

        private static ScanContext NewContext()
        {
            return new ScanContext
            {
                BindingTaskId = Guid.NewGuid().ToString("D"),
                Steps = new List<ScanFlowStepInfo>(),
                Rows = new List<ScanRow>(),
                Records = new List<ScanFlowScanRecordInfo>()
            };
        }

        private void ResetContext()
        {
            Session[ContextKey] = NewContext();
        }

        private bool IsLoggedIn()
        {
            return Session != null
                && Session["islogin"] is bool
                && (bool)Session["islogin"]
                && !string.IsNullOrWhiteSpace(Convert.ToString(Session["userid"]));
        }

        private bool HasPermission(string privilegeName)
        {
            if (Session != null && Session["isadmin"] is bool && (bool)Session["isadmin"])
            {
                return true;
            }

            IList privileges = Session == null ? null : Session["iprivate"] as IList;
            if (privileges == null) return false;
            foreach (object privilege in privileges)
            {
                if (!string.Equals(Convert.ToString(GetPrivilegeMember(privilege, "menuid")),
                    MenuId, StringComparison.OrdinalIgnoreCase)) continue;

                int permission;
                return int.TryParse(Convert.ToString(
                    GetPrivilegeMember(privilege, privilegeName)), out permission)
                    && permission > 0;
            }

            return false;
        }

        private static object GetPrivilegeMember(object privilege, string memberName)
        {
            if (privilege == null) return null;
            Type type = privilege.GetType();
            PropertyInfo property = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(item => string.Equals(item.Name, memberName,
                    StringComparison.OrdinalIgnoreCase));
            if (property != null) return property.GetValue(privilege, null);
            FieldInfo field = type.GetFields(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(item => string.Equals(item.Name, memberName,
                    StringComparison.OrdinalIgnoreCase));
            return field == null ? null : field.GetValue(privilege);
        }

        private void RedirectToLogin(string message)
        {
            string loginUrl = ResolveUrl("~/login.aspx");
            string url = loginUrl + "?ReturnUrl="
                + Server.UrlEncode(Request.RawUrl);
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
            labMessage.Text = Server.HtmlEncode(message ?? string.Empty);
            labMessage.Visible = true;
            labMessage.CssClass = success ? "pda-message pda-ok" : "pda-message pda-error";
            labScanState.Text = message ?? string.Empty;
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
