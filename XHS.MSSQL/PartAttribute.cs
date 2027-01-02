using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Utility;
using XHS.IDAL;
using XHS.Model;

namespace XHS.MSSQL
{
    /// <summary>
    /// 零件属性 SQL Server 数据访问实现。
    /// </summary>
    public class PartAttribute : IPartAttribute
    {
        private const string SelectColumns =
            "PartAttributeId,PartMasterId,AttributeCode,AttributeValue";

        public List<PartAttributeInfo> GetPartAttributesByPartMasterId(int partMasterId)
        {
            const string sql = "select " + SelectColumns
                + " from dbo.tb_partattribute where PartMasterId=@PartMasterId"
                + " order by AttributeCode";
            SqlParameter[] pars =
            {
                new SqlParameter("@PartMasterId", SqlDbType.Int) { Value = partMasterId }
            };
            return _getPartAttributeInfo(sql, pars);
        }

        public PartAttributeInfo GetPartAttribute(int partAttributeId)
        {
            const string sql = "select " + SelectColumns
                + " from dbo.tb_partattribute where PartAttributeId=@PartAttributeId";
            SqlParameter[] pars =
            {
                new SqlParameter("@PartAttributeId", SqlDbType.Int) { Value = partAttributeId }
            };
            List<PartAttributeInfo> result = _getPartAttributeInfo(sql, pars);
            return result.Count == 0 ? null : result[0];
        }

        public ParamterInfo InsertPartAttributes(List<PartAttributeInfo> infos)
        {
            const string sql = "insert into dbo.tb_partattribute "
                + "(PartMasterId,AttributeCode,AttributeValue) "
                + "values (@PartMasterId,@AttributeCode,@AttributeValue)";
            return BuildParameterInfo(infos, sql, BuildInsertParameters);
        }

        public ParamterInfo UpdatePartAttributes(List<PartAttributeInfo> infos)
        {
            const string sql = "update dbo.tb_partattribute set "
                + "PartMasterId=@PartMasterId,AttributeCode=@AttributeCode,"
                + "AttributeValue=@AttributeValue where PartAttributeId=@PartAttributeId";
            return BuildParameterInfo(infos, sql, BuildUpdateParameters);
        }

        public ParamterInfo DeletePartAttributes(List<PartAttributeInfo> infos)
        {
            const string sql = "delete from dbo.tb_partattribute "
                + "where PartAttributeId=@PartAttributeId";
            return BuildParameterInfo(infos, sql, info => new[]
            {
                new SqlParameter("@PartAttributeId", SqlDbType.Int)
                {
                    Value = ToDbValue(info.PartAttributeId)
                }
            });
        }

        private static List<PartAttributeInfo> _getPartAttributeInfo(
            string querystring,
            SqlParameter[] pars)
        {
            DataSet dataSet = pars == null
                ? Data.getDataSet(querystring)
                : Data.getDataSet(querystring, pars);
            List<PartAttributeInfo> result = new List<PartAttributeInfo>();
            if (dataSet == null || dataSet.Tables.Count == 0)
            {
                return result;
            }

            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                result.Add(new PartAttributeInfo
                {
                    PartAttributeId = row.IsNull("PartAttributeId")
                        ? (int?)null
                        : Convert.ToInt32(row["PartAttributeId"]),
                    PartMasterId = row.IsNull("PartMasterId")
                        ? (int?)null
                        : Convert.ToInt32(row["PartMasterId"]),
                    AttributeCode = row.IsNull("AttributeCode")
                        ? null
                        : Convert.ToString(row["AttributeCode"]),
                    AttributeValue = row.IsNull("AttributeValue")
                        ? null
                        : Convert.ToString(row["AttributeValue"])
                });
            }

            return result;
        }

        private static ParamterInfo BuildParameterInfo(
            List<PartAttributeInfo> infos,
            string sql,
            Func<PartAttributeInfo, SqlParameter[]> parameterBuilder)
        {
            ParamterInfo parameterInfo = new ParamterInfo
            {
                Sql = sql,
                Type = CommandType.Text,
                AlSQL = new ArrayList(),
                AlPAR = new ArrayList(),
                AlCOM = new ArrayList()
            };

            if (infos == null)
            {
                return parameterInfo;
            }

            foreach (PartAttributeInfo info in infos)
            {
                if (info == null)
                {
                    continue;
                }

                parameterInfo.AlSQL.Add(sql);
                parameterInfo.AlPAR.Add(parameterBuilder(info));
                parameterInfo.AlCOM.Add(CommandType.Text);
            }

            return parameterInfo;
        }

        private static SqlParameter[] BuildInsertParameters(PartAttributeInfo info)
        {
            return new[]
            {
                new SqlParameter("@PartMasterId", SqlDbType.Int)
                {
                    Value = ToDbValue(info.PartMasterId)
                },
                new SqlParameter("@AttributeCode", SqlDbType.NVarChar, 100)
                {
                    Value = ToDbValue(info.AttributeCode)
                },
                new SqlParameter("@AttributeValue", SqlDbType.NVarChar, 500)
                {
                    Value = ToDbValue(info.AttributeValue)
                }
            };
        }

        private static SqlParameter[] BuildUpdateParameters(PartAttributeInfo info)
        {
            SqlParameter[] parameters = BuildInsertParameters(info);
            Array.Resize(ref parameters, 4);
            parameters[3] = new SqlParameter("@PartAttributeId", SqlDbType.Int)
            {
                Value = ToDbValue(info.PartAttributeId)
            };
            return parameters;
        }

        private static object ToDbValue(object value)
        {
            return value ?? DBNull.Value;
        }
    }
}
