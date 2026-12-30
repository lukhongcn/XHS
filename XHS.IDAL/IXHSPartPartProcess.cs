using System.Collections.Generic;
using ModuleWorkFlow.Model;
using XHS.Model;

namespace XHS.IDAL
{
    /// <summary>
    /// 零件工序查询数据访问接口。
    /// </summary>
    public interface IXHSPartPartProcess
    {
        List<XHSPartPartProcessInfo> GetPartProcesses(
            string customerAbbr,
            string partNo,
            string barcode,
            IList<string> qrDateCodes);

        List<XHSPartPartProcessInfo> GetPartProcessesByPartNoId(string partNoId);

        List<XHSPartPartProcessInfo> GetPartProcessesByPartNoIdAndProcessIdAndStatusId(
            string partNoId,
            string processId,
            string statusId);

        List<XHSPartPartProcessInfo> GetReadyPartProcessesByPartNoIdExcludingPriceTypes(
            string partNoId,
            string statusId,
            IList<string> excludedPriceTypes);

        XHSPartPartProcessInfo GetBarcodePartProcess(
            string partNoId,
            string processId,
            string statusId);

        bool PartProcessExists(string moduleId, string partNoId, int? processOrder);

        int CreatePartProcess(PartProcessInfo processInfo);

        ModuleWorkFlow.Model.ParamterInfo UpdatePartProcessFromModifyEdit(
            List<PartPartProcessInfo> source);

        ModuleWorkFlow.Model.ParamterInfo updateDiscount(string partNoId);

        ModuleWorkFlow.Model.ParamterInfo UpdatePartNoId(
            string partNoId,
            string replacementPartNoId);

        ModuleWorkFlow.Model.ParamterInfo UpdateStatusByPartNoIdAndProcessNo(
            string partNoId,
            int? processNo,
            string sourceStatusId,
            string targetStatusId);

        ModuleWorkFlow.Model.ParamterInfo DeletePartProcessesByPartNoId(
            string partNoId);
    }
}
