using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Services;
using System.Web.Services;
using BLL;
using XHS.Model;

namespace ModuleWorkFlow.Api.Scan
{
    /// <summary>
    /// 供 WinForms 扫描程序调用的标签绑定扫描记录服务。
    /// 服务只负责保存扫描事件，不替代网页端的扫描校验流程。
    /// </summary>
    [WebService(Namespace = "http://xhs.local/api/scan/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ScriptService]
    public class LabelBindingScanService : WebService
    {
        private const string LabelBindingFlowCode = "LABEL_BINDING";
        private const string WxpdaBushingFlowCode = "WXPDA_BUSHING";

        [WebMethod(Description = "保存一条标签绑定扫描记录。")]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json, UseHttpGet = false)]
        public LabelBindingScanResponse SaveScan(LabelBindingScanRequest request)
        {
            if (request == null)
            {
                return Failure("请求内容不能为空。", null, null, null, null);
            }

            string flowCode = string.IsNullOrWhiteSpace(request.FlowCode)
                ? LabelBindingFlowCode
                : request.FlowCode.Trim();
            if (!IsSupportedFlowCode(flowCode))
            {
                return Failure(
                    "当前服务只支持 LABEL_BINDING 或 WXPDA_BUSHING 流程。",
                    flowCode,
                    request.StepCode,
                    null,
                    null);
            }

            string stepCode = (request.StepCode ?? string.Empty).Trim();
            if (stepCode.Length == 0)
            {
                return Failure("StepCode 不能为空。", flowCode, stepCode, null, null);
            }

            string scanContent = request.ScanContent ?? string.Empty;
            if (scanContent.Trim().Length == 0)
            {
                return Failure("ScanContent 不能为空。", flowCode, stepCode, null, null);
            }

            ScanFlowStepInfo step = new ScanFlowStep()
                .GetStepsByFlowCode(flowCode)
                .FirstOrDefault(item => item != null
                    && string.Equals(item.StepCode, stepCode, StringComparison.OrdinalIgnoreCase));
            if (step == null || !step.FlowId.HasValue || !step.StepId.HasValue)
            {
                return Failure("未找到有效的扫描流程步骤：" + stepCode, flowCode, stepCode, null, null);
            }

            DateTime scanTime;
            if (string.IsNullOrWhiteSpace(request.ScanTime))
            {
                scanTime = DateTime.Now;
            }
            else if (!DateTime.TryParse(
                request.ScanTime,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal,
                out scanTime))
            {
                return Failure("ScanTime 格式无效，请使用 ISO 8601 日期时间。", flowCode, stepCode, step.FlowId, step.StepId);
            }

            string bindingTaskId = (request.BindingTaskId ?? string.Empty).Trim();
            if (bindingTaskId.Length == 0)
            {
                bindingTaskId = Guid.NewGuid().ToString("D");
            }
            if (bindingTaskId.Length > 36)
            {
                return Failure("BindingTaskId 长度不能超过 36 个字符。", flowCode, stepCode, step.FlowId, step.StepId);
            }

            string scanUser = (request.ScanUser ?? string.Empty).Trim();
            if (scanUser.Length == 0 && Context != null && Context.User != null && Context.User.Identity != null)
            {
                scanUser = Context.User.Identity.Name;
            }
            if (scanUser.Length == 0)
            {
                return Failure("ScanUser 不能为空。", flowCode, stepCode, step.FlowId, step.StepId);
            }

            ScanFlowScanRecordInfo record = new ScanFlowScanRecordInfo
            {
                FlowId = step.FlowId,
                FlowCode = flowCode,
                BindingTaskId = bindingTaskId,
                StepId = step.StepId,
                StepCode = step.StepCode,
                SeqNo = request.SeqNo,
                ScanContent = scanContent,
                RuleId = request.RuleId,
                RuleName = string.IsNullOrWhiteSpace(request.RuleName) ? step.RuleName : request.RuleName.Trim(),
                BarcodeType = request.BarcodeType,
                Status = string.IsNullOrWhiteSpace(request.Status) ? "已完成" : request.Status.Trim(),
                ScanUser = scanUser,
                DeviceInfo = string.IsNullOrWhiteSpace(request.DeviceInfo)
                    ? (Context == null || Context.Request == null ? null : Context.Request.UserAgent)
                    : request.DeviceInfo.Trim(),
                ClientIp = string.IsNullOrWhiteSpace(request.ClientIp)
                    ? (Context == null || Context.Request == null ? null : Context.Request.UserHostAddress)
                    : request.ClientIp.Trim(),
                ScanTime = scanTime
            };

            string saveError = new ScanFlowScanRecord().SaveRecords(new List<ScanFlowScanRecordInfo> { record });
            if (!string.IsNullOrWhiteSpace(saveError))
            {
                return Failure(saveError, flowCode, stepCode, step.FlowId, step.StepId);
            }

            return new LabelBindingScanResponse
            {
                Success = true,
                Message = "扫描记录保存成功。",
                BindingTaskId = bindingTaskId,
                FlowCode = flowCode,
                StepCode = step.StepCode,
                FlowId = step.FlowId,
                StepId = step.StepId
            };
        }

        private static bool IsSupportedFlowCode(string flowCode)
        {
            return string.Equals(flowCode, LabelBindingFlowCode, StringComparison.OrdinalIgnoreCase)
                || string.Equals(flowCode, WxpdaBushingFlowCode, StringComparison.OrdinalIgnoreCase);
        }

        private static LabelBindingScanResponse Failure(
            string message,
            string flowCode,
            string stepCode,
            int? flowId,
            int? stepId)
        {
            return new LabelBindingScanResponse
            {
                Success = false,
                Message = message,
                FlowCode = flowCode,
                StepCode = stepCode,
                FlowId = flowId,
                StepId = stepId
            };
        }
    }

    public class LabelBindingScanRequest
    {
        public string FlowCode { get; set; }
        public string BindingTaskId { get; set; }
        public string StepCode { get; set; }
        public int? SeqNo { get; set; }
        public string ScanContent { get; set; }
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string BarcodeType { get; set; }
        public string Status { get; set; }
        public string ScanUser { get; set; }
        public string DeviceInfo { get; set; }
        public string ClientIp { get; set; }
        public string ScanTime { get; set; }
    }

    public class LabelBindingScanResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string BindingTaskId { get; set; }
        public string FlowCode { get; set; }
        public string StepCode { get; set; }
        public int? FlowId { get; set; }
        public int? StepId { get; set; }
    }
}
