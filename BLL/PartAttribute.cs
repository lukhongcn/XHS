using System.Collections;
using System.Collections.Generic;
using ModuleWorkFlow.business;
using XHS.IDAL;
using XHS.Model;

namespace XHS.BLL
{
    /// <summary>
    /// 零件属性业务层。
    /// </summary>
    public class PartAttribute
    {
        private readonly IPartAttribute dal;

        public PartAttribute()
        {
            dal = XHS.DALFactory.PartAttribute.Create();
        }

        public List<PartAttributeInfo> GetPartAttributesByPartMasterId(int partMasterId)
        {
            return dal.GetPartAttributesByPartMasterId(partMasterId);
        }

        public PartAttributeInfo GetPartAttribute(int partAttributeId)
        {
            return dal.GetPartAttribute(partAttributeId);
        }

        public string InsertPartAttributes(List<PartAttributeInfo> infos)
        {
            string validationMessage = Validate(infos);
            if (!string.IsNullOrWhiteSpace(validationMessage))
            {
                return validationMessage;
            }

            ParamterInfo parameterInfo = dal.InsertPartAttributes(infos);
            IList source = new ArrayList { parameterInfo };
            return Common.Save(source) ? string.Empty : "保存失败。";
        }

        public string UpdatePartAttributes(List<PartAttributeInfo> infos)
        {
            string validationMessage = Validate(infos);
            if (!string.IsNullOrWhiteSpace(validationMessage))
            {
                return validationMessage;
            }

            ParamterInfo parameterInfo = dal.UpdatePartAttributes(infos);
            IList source = new ArrayList { parameterInfo };
            return Common.Save(source) ? string.Empty : "保存失败。";
        }

        public string DeletePartAttributes(List<PartAttributeInfo> infos)
        {
            ParamterInfo parameterInfo = dal.DeletePartAttributes(infos);
            IList source = new ArrayList { parameterInfo };
            return Common.Save(source) ? string.Empty : "保存失败。";
        }

        private static string Validate(List<PartAttributeInfo> infos)
        {
            if (infos == null)
            {
                return string.Empty;
            }

            foreach (PartAttributeInfo info in infos)
            {
                if (info == null)
                {
                    continue;
                }

                if (!info.PartMasterId.HasValue || info.PartMasterId.Value <= 0)
                {
                    return "PartMasterId 必须大于 0。";
                }

                if (string.IsNullOrWhiteSpace(info.AttributeCode))
                {
                    return "属性编码不能为空。";
                }
            }

            return string.Empty;
        }
    }
}
