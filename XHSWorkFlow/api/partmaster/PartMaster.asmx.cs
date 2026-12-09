using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Services;
using System.Web.Services;
using XHS.BLL;
using XHS.Model;

namespace ModuleWorkFlow.Api.PartMaster
{
    /// <summary>
    /// Provides part master lookup by customer abbreviation and JHS part number.
    /// </summary>
    [WebService(Namespace = "http://xhs.local/api/partmaster/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [ScriptService]
    public class PartMasterService : WebService
    {
        /// <summary>
        /// Returns the matching main part and its direct sub-parts.
        /// </summary>
        [WebMethod(Description = "根据客户简称和本厂零件编号查询零件主数据")]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json, UseHttpGet = false)]
        public PartMasterTreeResponse GetPartMasterInfo(string customerabbr, string jhspartno)
        {
            string normalizedCustomerAbbr = (customerabbr ?? string.Empty).Trim();
            string normalizedJhsPartNo = (jhspartno ?? string.Empty).Trim();
            if (normalizedCustomerAbbr.Length == 0 || normalizedJhsPartNo.Length == 0)
            {
                return Failure("customerabbr 和 jhspartno 不能为空。", new List<PartMasterInfo>());
            }

            List<PartMasterInfo> records = new XHS.BLL.PartMaster()
                .GetPartMasterTreeByCustomerAbbrAndJHSPartNo(normalizedCustomerAbbr, normalizedJhsPartNo)
                ?? new List<PartMasterInfo>();

            PartMasterInfo mainPart = records.FirstOrDefault(item => item != null
                && string.IsNullOrWhiteSpace(item.ParentPartNo)
                && string.Equals(item.JHSPartNo, normalizedJhsPartNo, StringComparison.OrdinalIgnoreCase));

            if (mainPart == null)
            {
                return Failure("未找到对应的主件零件主数据。", records);
            }

            List<PartMasterInfo> subParts = records
                .Where(item => item != null
                    && string.Equals(item.ParentPartNo, mainPart.JHSPartNo, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return new PartMasterTreeResponse
            {
                Success = true,
                Message = "零件主件和子件查询成功。",
                MainPart = mainPart,
                SubParts = subParts
            };
        }

        private static PartMasterTreeResponse Failure(string message, List<PartMasterInfo> records)
        {
            return new PartMasterTreeResponse
            {
                Success = false,
                Message = message,
                MainPart = null,
                SubParts = records ?? new List<PartMasterInfo>()
            };
        }
    }

    public class PartMasterTreeResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public PartMasterInfo MainPart { get; set; }
        public List<PartMasterInfo> SubParts { get; set; }
    }
}
