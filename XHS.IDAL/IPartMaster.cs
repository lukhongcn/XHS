using System.Collections.Generic;
using XHS.Model;

namespace XHS.IDAL
{
    /// <summary>
    /// 零件主数据数据访问接口。
    /// </summary>
    public interface IPartMaster
    {
        List<PartMasterInfo> GetPartMasters();

        List<PartMasterInfo> GetPartMasters(string jhsPartNo, string customerMaterialNo);

        List<PartMasterInfo> GetPartByCustomerAbbr(string customerAbbr);

        List<PartMasterInfo> GetRootPartMastersByCustomerAbbr(string customerAbbr, string jhsPartNo, string customerMaterialNo);

        List<PartMasterInfo> GetPartMasterTreeByCustomerAbbrAndJHSPartNo(string customerAbbr, string jhsPartNo);

        PartMasterInfo GetPartMaster(int partMasterId);

        PartInfo GetPartMasterByJHSPartNo(string jhsPartNo);
        PartInfo GetPartMasterByCustomerMaterialNo(string customerMaterialNo);

        ParamterInfo InsertPartMasters(List<PartMasterInfo> infos);

        ParamterInfo UpdatePartMasters(List<PartMasterInfo> infos);

        ParamterInfo DeletePartMasters(List<PartMasterInfo> infos);
    }
}
