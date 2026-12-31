using System.Collections.Generic;
using XHS.Model;

namespace XHS.IDAL
{
    /// <summary>
    /// 零件属性数据访问接口。
    /// </summary>
    public interface IPartAttribute
    {
        List<PartAttributeInfo> GetPartAttributesByPartMasterId(int partMasterId);

        PartAttributeInfo GetPartAttribute(int partAttributeId);

        ParamterInfo InsertPartAttributes(List<PartAttributeInfo> infos);

        ParamterInfo UpdatePartAttributes(List<PartAttributeInfo> infos);

        ParamterInfo DeletePartAttributes(List<PartAttributeInfo> infos);
    }
}
