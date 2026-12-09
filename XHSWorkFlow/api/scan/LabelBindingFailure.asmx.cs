using System;
using System.Globalization;
using System.Web.Script.Services;
using System.Web.Services;
using XHS.Model;

namespace ModuleWorkFlow.Api.Scan
{
    /// <summary>
    /// Saves PDA label-binding failure records.
    /// </summary>
    [WebService(Namespace = "http://xhs.local/api/scan/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ScriptService]
    public class LabelBindingFailureService : WebService
    {
        [WebMethod(Description = "保存一条 PDA 标签绑定失败记录")]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json, UseHttpGet = false)]
        public LabelBindingFailureResponse SaveFailure(LabelBindingFailureRequest request)
        {
            if (request == null)
            {
                return Failure("请求内容不能为空。", null);
            }

            string failureType = (request.FailureType ?? string.Empty).Trim();
            if (failureType.Length == 0)
            {
                return Failure("FailureType 不能为空。", request.BindingTaskId);
            }

            string failureReason = (request.FailureReason ?? string.Empty).Trim();
            if (failureReason.Length == 0)
            {
                return Failure("FailureReason 不能为空。", request.BindingTaskId);
            }

            string bindingTaskId = (request.BindingTaskId ?? string.Empty).Trim();
            if (bindingTaskId.Length == 0)
            {
                bindingTaskId = Guid.NewGuid().ToString("D");
            }
            if (bindingTaskId.Length > 36)
            {
                return Failure("BindingTaskId 长度不能超过 36 个字符。", bindingTaskId);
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
                return Failure("ScanTime 格式无效，请使用 ISO 8601 日期时间。", bindingTaskId);
            }

            string operatorName = (request.OperatorName ?? string.Empty).Trim();
            if (operatorName.Length == 0
                && Context != null
                && Context.User != null
                && Context.User.Identity != null)
            {
                operatorName = Context.User.Identity.Name;
            }
            if (operatorName.Length == 0)
            {
                return Failure("OperatorName 不能为空。", bindingTaskId);
            }

            LabelBindingPdaScanFailureInfo info = new LabelBindingPdaScanFailureInfo
            {
                BindingTaskId = bindingTaskId,
                CustomerRawCode = TrimOrNull(request.CustomerRawCode),
                ScanRawCode = TrimOrNull(request.ScanRawCode),
                ScanStage = TrimOrNull(request.ScanStage),
                FailureType = failureType,
                FailureReason = failureReason,
                ParsedBarcodeType = TrimOrNull(request.ParsedBarcodeType),
                RuleId = request.RuleId,
                RuleName = TrimOrNull(request.RuleName),
                ParsedPartNo = TrimOrNull(request.ParsedPartNo),
                ParsedBatchNo = TrimOrNull(request.ParsedBatchNo),
                ParsedQty = request.ParsedQty,
                OperatorName = operatorName,
                DeviceInfo = string.IsNullOrWhiteSpace(request.DeviceInfo)
                    ? (Context == null || Context.Request == null ? null : Context.Request.UserAgent)
                    : request.DeviceInfo.Trim(),
                ClientIp = string.IsNullOrWhiteSpace(request.ClientIp)
                    ? (Context == null || Context.Request == null ? null : Context.Request.UserHostAddress)
                    : request.ClientIp.Trim(),
                ScanTime = scanTime,
                IsProcessed = false
            };

            bool saved = new global::BLL.LabelBindingFailure().Save(info);
            return saved
                ? new LabelBindingFailureResponse
                {
                    Success = true,
                    Message = "PDA 绑定失败记录保存成功。",
                    BindingTaskId = bindingTaskId,
                    FailureType = failureType
                }
                : Failure("PDA 绑定失败记录保存失败。", bindingTaskId);
        }

        private static LabelBindingFailureResponse Failure(string message, string bindingTaskId)
        {
            return new LabelBindingFailureResponse
            {
                Success = false,
                Message = message,
                BindingTaskId = bindingTaskId
            };
        }

        private static string TrimOrNull(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    public class LabelBindingFailureRequest
    {
        public string BindingTaskId { get; set; }
        public string CustomerRawCode { get; set; }
        public string ScanRawCode { get; set; }
        public string ScanStage { get; set; }
        public string FailureType { get; set; }
        public string FailureReason { get; set; }
        public string ParsedBarcodeType { get; set; }
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string ParsedPartNo { get; set; }
        public string ParsedBatchNo { get; set; }
        public decimal? ParsedQty { get; set; }
        public string OperatorName { get; set; }
        public string DeviceInfo { get; set; }
        public string ClientIp { get; set; }
        public string ScanTime { get; set; }
    }

    public class LabelBindingFailureResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string BindingTaskId { get; set; }
        public string FailureType { get; set; }
    }
}
