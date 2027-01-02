using XHS.IDAL;

namespace XHS.DALFactory
{
    /// <summary>
    /// 零件属性数据访问实例工厂。
    /// </summary>
    public class PartAttribute
    {
        public static IPartAttribute Create()
        {
            return new XHS.MSSQL.PartAttribute();
        }
    }
}
