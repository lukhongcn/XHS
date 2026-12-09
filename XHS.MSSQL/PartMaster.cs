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
    /// 零件主数据 SQL Server 数据访问实现。
    /// </summary>
    public class PartMaster : IPartMaster
    {
        private const string SelectColumns =
            "PartMasterId,JHSPartNo,CustomerMaterialNo,CustomerAbbr,CustomerMaterialNo as MaterialNo,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo,standardProcessName,ParentPartNo,ComponentQuantity,ErpPartNo";

        public List<PartMasterInfo> GetPartMasters()
        {
            DataSet dataSet = Data.getDataSet(
                "select " + SelectColumns + " from tb_PartMaster order by SortOrder asc");
            return BuildPartMasters(dataSet);
        }

        public List<PartMasterInfo> GetPartMasters(string jhsPartNo, string customerMaterialNo)
        {
            const string sql =
                "select " + SelectColumns + " from tb_PartMaster " +
                "where (@JHSPartNo = '' or JHSPartNo like @JHSPartNo) " +
                "and (@CustomerMaterialNo = N'' or CustomerMaterialNo like @CustomerMaterialNo) " +
                "order by SortOrder asc";
            string normalizedJhsPartNo = (jhsPartNo ?? string.Empty).Trim();
            string normalizedCustomerMaterialNo = (customerMaterialNo ?? string.Empty).Trim();
            SqlParameter[] parameters =
            {
                new SqlParameter("@JHSPartNo", SqlDbType.VarChar, 20) { Value = string.IsNullOrWhiteSpace(normalizedJhsPartNo) ? string.Empty : "%" + normalizedJhsPartNo + "%" },
                new SqlParameter("@CustomerMaterialNo", SqlDbType.NVarChar, 100) { Value = string.IsNullOrWhiteSpace(normalizedCustomerMaterialNo) ? string.Empty : "%" + normalizedCustomerMaterialNo + "%" }
            };
            return BuildPartMasters(Data.getDataSet(sql, parameters));
        }

        public List<PartMasterInfo> GetPartByCustomerAbbr(string customerAbbr)
        {
            const string sql =
                "select " + SelectColumns + " from tb_PartMaster " +
                "where CustomerAbbr=@CustomerAbbr order by SortOrder asc";
            SqlParameter[] parameters =
            {
                new SqlParameter("@CustomerAbbr", SqlDbType.NVarChar, 50)
                {
                    Value = (object)(customerAbbr ?? string.Empty).Trim()
                }
            };
            return _getPartMasterInfo(sql, parameters);
        }

        public List<PartMasterInfo> GetRootPartMastersByCustomerAbbr(
            string customerAbbr,
            string jhsPartNo,
            string customerMaterialNo)
        {
            const string sql =
                "select " + SelectColumns + " from tb_PartMaster " +
                "where (@CustomerAbbr = N'' or CustomerAbbr=@CustomerAbbr) " +
                "and ParentPartNo is null " +
                "and (@JHSPartNo = N'' or JHSPartNo like @JHSPartNo) " +
                "and (@CustomerMaterialNo = N'' or CustomerMaterialNo like @CustomerMaterialNo) " +
                "order by SortOrder asc, JHSPartNo asc";

            string normalizedCustomerAbbr = (customerAbbr ?? string.Empty).Trim();
            string normalizedJhsPartNo = (jhsPartNo ?? string.Empty).Trim();
            string normalizedCustomerMaterialNo = (customerMaterialNo ?? string.Empty).Trim();
            SqlParameter[] parameters =
            {
                new SqlParameter("@CustomerAbbr", SqlDbType.NVarChar, 50)
                {
                    Value = normalizedCustomerAbbr
                },
                new SqlParameter("@JHSPartNo", SqlDbType.VarChar, 20)
                {
                    Value = string.IsNullOrWhiteSpace(normalizedJhsPartNo)
                        ? string.Empty
                        : "%" + normalizedJhsPartNo + "%"
                },
                new SqlParameter("@CustomerMaterialNo", SqlDbType.NVarChar, 100)
                {
                    Value = string.IsNullOrWhiteSpace(normalizedCustomerMaterialNo)
                        ? string.Empty
                        : "%" + normalizedCustomerMaterialNo + "%"
                }
            };

            return _getPartMasterInfo(sql, parameters);
        }

        public List<PartMasterInfo> GetPartMasterTreeByCustomerAbbrAndJHSPartNo(
            string customerAbbr,
            string jhsPartNo)
        {
            const string sql =
                "select " + SelectColumns + " from tb_PartMaster " +
                "where CustomerAbbr=@CustomerAbbr " +
                "and (JHSPartNo=@JHSPartNo or ParentPartNo=@JHSPartNo) " +
                "order by case when ParentPartNo is null then 0 else 1 end, SortOrder asc, JHSPartNo asc";

            SqlParameter[] parameters =
            {
                new SqlParameter("@CustomerAbbr", SqlDbType.NVarChar, 50)
                {
                    Value = (customerAbbr ?? string.Empty).Trim()
                },
                new SqlParameter("@JHSPartNo", SqlDbType.NVarChar, 200)
                {
                    Value = (jhsPartNo ?? string.Empty).Trim()
                }
            };

            return _getPartMasterInfo(sql, parameters);
        }

        public PartMasterInfo GetPartMaster(int partMasterId)
        {
            List<PartMasterInfo> result = BuildPartMasters(Data.getDataSet(
                "select " + SelectColumns + " from tb_PartMaster where PartMasterId=" + partMasterId));
            return result.Count == 0 ? null : result[0];
        }

        public PartInfo GetPartMasterByJHSPartNo(string jhsPartNo)
        {
            string safePartNo = (jhsPartNo ?? string.Empty).Trim().Replace("'", "''");
            List<PartMasterInfo> result = BuildPartMasters(Data.getDataSet(
                "select " + SelectColumns + " from tb_PartMaster where JHSPartNo='" + safePartNo + "'"));
            return result.Count == 0 ? null : ToPartInfo(result[0]);
        }

        public PartInfo GetPartMasterByCustomerMaterialNo(string customerMaterialNo)
        {
            const string sql = "select " + SelectColumns + " from tb_PartMaster where CustomerMaterialNo=@CustomerMaterialNo";
            DataSet dataSet = Data.getDataSet(sql, new[]
            {
                new SqlParameter("@CustomerMaterialNo", SqlDbType.NVarChar, 100) { Value = (object)(customerMaterialNo ?? string.Empty).Trim() }
            });
            List<PartMasterInfo> result = BuildPartMasters(dataSet);
            return result.Count == 0 ? null : ToPartInfo(result[0]);
        }

        private static PartInfo ToPartInfo(PartMasterInfo source)
        {
            return new PartInfo
            {
                PartMasterId = source.PartMasterId,
                JHSPartNo = source.JHSPartNo,
                MaterialNo = source.MaterialNo,
                CustomerMaterialNo = source.CustomerMaterialNo ?? source.MaterialNo,
                CustomerAbbr = source.CustomerAbbr,
                MaterialName = source.MaterialName,
                ProcessType = source.ProcessType,
                LabelInfo = source.LabelInfo,
                HasSteelStamp = source.HasSteelStamp,
                LabelFormat = source.LabelFormat,
                SortOrder = source.SortOrder,
                Remark = source.Remark,
                JHSMaterialNo = source.JHSPartNo,
                PartType = source.ProcessType
            };
        }

        public ParamterInfo InsertPartMasters(List<PartMasterInfo> infos)
        {
            const string sql =
                "insert into tb_PartMaster (JHSPartNo,CustomerMaterialNo,CustomerAbbr,MaterialName,ProcessType,LabelInfo,HasSteelStamp,LabelFormat,SortOrder,Remark,BatchNo) " +
                "values (@JHSPartNo,@CustomerMaterialNo,@CustomerAbbr,@MaterialName,@ProcessType,@LabelInfo,@HasSteelStamp,@LabelFormat,@SortOrder,@Remark,@BatchNo)";
            return BuildParamterInfo(infos, sql, BuildInsertParameters);
        }

        public ParamterInfo UpdatePartMasters(List<PartMasterInfo> infos)
        {
            const string sql =
                "update tb_PartMaster set JHSPartNo=@JHSPartNo,CustomerMaterialNo=@CustomerMaterialNo,CustomerAbbr=@CustomerAbbr,MaterialName=@MaterialName," +
                "ProcessType=@ProcessType,LabelInfo=@LabelInfo,HasSteelStamp=@HasSteelStamp,LabelFormat=@LabelFormat," +
                "SortOrder=@SortOrder,Remark=@Remark,BatchNo=@BatchNo where PartMasterId=@PartMasterId";
            return BuildParamterInfo(infos, sql, BuildUpdateParameters);
        }

        public ParamterInfo DeletePartMasters(List<PartMasterInfo> infos)
        {
            const string sql = "delete from tb_PartMaster where PartMasterId=@PartMasterId";
            return BuildParamterInfo(infos, sql, info => new[]
            {
                new SqlParameter("@PartMasterId", SqlDbType.Int) { Value = ToDbValue(info.PartMasterId) }
            });
        }

        private static List<PartMasterInfo> _getPartMasterInfo(string querystring, SqlParameter[] pars)
        {
            DataSet dataSet = pars == null
                ? Data.getDataSet(querystring)
                : Data.getDataSet(querystring, pars);
            return BuildPartMasters(dataSet);
        }

        private static List<PartMasterInfo> BuildPartMasters(DataSet dataSet)
        {
            List<PartMasterInfo> result = new List<PartMasterInfo>();
            if (dataSet == null || dataSet.Tables.Count == 0)
            {
                return result;
            }

            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                result.Add(new PartMasterInfo
                {
                    PartMasterId = row.IsNull("PartMasterId") ? (int?)null : Convert.ToInt32(row["PartMasterId"]),
                    JHSPartNo = row.IsNull("JHSPartNo") ? null : Convert.ToString(row["JHSPartNo"]),
                    MaterialNo = row.IsNull("MaterialNo") ? null : Convert.ToString(row["MaterialNo"]),
                    CustomerMaterialNo = row.IsNull("CustomerMaterialNo") ? null : Convert.ToString(row["CustomerMaterialNo"]),
                    CustomerAbbr = row.IsNull("CustomerAbbr") ? null : Convert.ToString(row["CustomerAbbr"]),
                    MaterialName = row.IsNull("MaterialName") ? null : Convert.ToString(row["MaterialName"]),
                    ProcessType = row.IsNull("ProcessType") ? null : Convert.ToString(row["ProcessType"]),
                    LabelInfo = row.IsNull("LabelInfo") ? null : Convert.ToString(row["LabelInfo"]),
                    HasSteelStamp = row.IsNull("HasSteelStamp") ? null : Convert.ToString(row["HasSteelStamp"]),
                    LabelFormat = row.IsNull("LabelFormat") ? null : Convert.ToString(row["LabelFormat"]),
                    SortOrder = row.IsNull("SortOrder") ? (int?)null : Convert.ToInt32(row["SortOrder"]),
                    Remark = row.IsNull("Remark") ? null : Convert.ToString(row["Remark"]),
                    BatchNo = row.IsNull("BatchNo") ? null : Convert.ToString(row["BatchNo"]),
                    StandardProcessName = row.IsNull("standardProcessName")
                        ? null
                        : Convert.ToString(row["standardProcessName"]),
                    ParentPartNo = row.IsNull("ParentPartNo") ? null : Convert.ToString(row["ParentPartNo"]),
                    ComponentQuantity = row.IsNull("ComponentQuantity")
                        ? (int?)null
                        : Convert.ToInt32(row["ComponentQuantity"]),
                    ErpPartNo = row.IsNull("ErpPartNo") ? null : Convert.ToString(row["ErpPartNo"])
                });
            }

            return result;
        }

        private static ParamterInfo BuildParamterInfo(
            List<PartMasterInfo> infos,
            string sql,
            Func<PartMasterInfo, SqlParameter[]> parameterBuilder)
        {
            ParamterInfo paramterInfo = new ParamterInfo
            {
                Sql = sql,
                Type = CommandType.Text,
                AlSQL = new ArrayList(),
                AlPAR = new ArrayList(),
                AlCOM = new ArrayList()
            };

            if (infos == null)
            {
                return paramterInfo;
            }

            foreach (PartMasterInfo info in infos)
            {
                if (info == null)
                {
                    continue;
                }

                paramterInfo.AlSQL.Add(sql);
                paramterInfo.AlPAR.Add(parameterBuilder(info));
                paramterInfo.AlCOM.Add(CommandType.Text);
            }

            return paramterInfo;
        }

        private static SqlParameter[] BuildInsertParameters(PartMasterInfo info)
        {
            return new[]
            {
                new SqlParameter("@JHSPartNo", SqlDbType.VarChar, 20) { Value = ToDbValue(info.JHSPartNo) },
                new SqlParameter("@CustomerMaterialNo", SqlDbType.NVarChar, 100) { Value = ToDbValue(info.CustomerMaterialNo ?? info.MaterialNo) },
                new SqlParameter("@CustomerAbbr", SqlDbType.NVarChar, 50) { Value = ToDbValue(info.CustomerAbbr ?? string.Empty) },
                new SqlParameter("@MaterialName", SqlDbType.NVarChar, 100) { Value = ToDbValue(info.MaterialName) },
                new SqlParameter("@ProcessType", SqlDbType.NVarChar, 20) { Value = ToDbValue(info.ProcessType) },
                new SqlParameter("@LabelInfo", SqlDbType.NVarChar, 100) { Value = ToDbValue(info.LabelInfo) },
                new SqlParameter("@HasSteelStamp", SqlDbType.VarChar, 10) { Value = ToDbValue(info.HasSteelStamp) },
                new SqlParameter("@LabelFormat", SqlDbType.NVarChar, 10) { Value = ToDbValue(info.LabelFormat) },
                new SqlParameter("@SortOrder", SqlDbType.Int) { Value = ToDbValue(info.SortOrder) },
                new SqlParameter("@Remark", SqlDbType.NVarChar, 200) { Value = ToDbValue(info.Remark) },
                new SqlParameter("@BatchNo", SqlDbType.NVarChar, 50) { Value = ToDbValue(info.BatchNo) }
            };
        }

        private static SqlParameter[] BuildUpdateParameters(PartMasterInfo info)
        {
            return new[]
            {
                new SqlParameter("@PartMasterId", SqlDbType.Int) { Value = ToDbValue(info.PartMasterId) },
                new SqlParameter("@JHSPartNo", SqlDbType.VarChar, 20) { Value = ToDbValue(info.JHSPartNo) },
                new SqlParameter("@CustomerMaterialNo", SqlDbType.NVarChar, 100) { Value = ToDbValue(info.CustomerMaterialNo ?? info.MaterialNo) },
                new SqlParameter("@CustomerAbbr", SqlDbType.NVarChar, 50) { Value = ToDbValue(info.CustomerAbbr ?? string.Empty) },
                new SqlParameter("@MaterialName", SqlDbType.NVarChar, 100) { Value = ToDbValue(info.MaterialName) },
                new SqlParameter("@ProcessType", SqlDbType.NVarChar, 20) { Value = ToDbValue(info.ProcessType) },
                new SqlParameter("@LabelInfo", SqlDbType.NVarChar, 100) { Value = ToDbValue(info.LabelInfo) },
                new SqlParameter("@HasSteelStamp", SqlDbType.VarChar, 10) { Value = ToDbValue(info.HasSteelStamp) },
                new SqlParameter("@LabelFormat", SqlDbType.NVarChar, 10) { Value = ToDbValue(info.LabelFormat) },
                new SqlParameter("@SortOrder", SqlDbType.Int) { Value = ToDbValue(info.SortOrder) },
                new SqlParameter("@Remark", SqlDbType.NVarChar, 200) { Value = ToDbValue(info.Remark) },
                new SqlParameter("@BatchNo", SqlDbType.NVarChar, 50) { Value = ToDbValue(info.BatchNo) }
            };
        }

        private static object ToDbValue(object value)
        {
            return value ?? DBNull.Value;
        }
    }
}
