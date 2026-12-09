using System;
using System.Data;
using System.Data.SqlClient;
using Utility;

namespace BarcodeDesigner
{
    /// <summary>
    /// BarcodeDesigner 专用登录服务。
    /// 直接使用 JSON 连接配置，不依赖旧 ModuleWorkFlow.BLL 的 App.config 读取方式。
    /// </summary>
    public sealed class BarcodeDesignerLoginService
    {
        public bool TryLogin(
            string userName,
            string password,
            string menuId,
            out string message)
        {
            message = string.Empty;
            if (string.IsNullOrWhiteSpace(userName)
                || string.IsNullOrWhiteSpace(password))
            {
                message = "请输入员工编号和密码。";
                return false;
            }

            try
            {
                using (SqlConnection connection = new SqlConnection(
                    BarcodeDesignerConnectionStringUtil.GetConnectionString()))
                {
                    connection.Open();
                    BarcodeUser user = GetUser(connection, userName.Trim());
                    if (user == null
                        || !string.Equals(
                            user.Password ?? string.Empty,
                            password,
                            StringComparison.Ordinal))
                    {
                        message = "登录失败，员工编号或密码不正确。";
                        return false;
                    }

                    if (user.IsResignation != 0)
                    {
                        message = "该账号已离职，禁止登录。";
                        return false;
                    }

                    if (user.IsAdmin != 0 || HasAddPermission(
                        connection,
                        user.UserName,
                        user.DepartmentId,
                        menuId))
                    {
                        return true;
                    }

                    message = "当前账号没有权限。";
                    return false;
                }
            }
            catch (SqlException ex)
            {
                message = string.Format(
                    "登录服务失败（SQL {0}）：{1}",
                    ex.Number,
                    ex.Message);
                return false;
            }
            catch (Exception)
            {
                message = "登录服务异常，请检查 BarcodeDesignerConnection.json 和数据库配置。";
                return false;
            }
        }

        private static BarcodeUser GetUser(
            SqlConnection connection,
            string userName)
        {
            const string sql = @"
select top 1
    UserName,
    [PassWord],
    DepartmentId,
    IsAdmin,
    IsResignation
from dbo.tb_user
where UserName = @UserName";

            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add(
                    "@UserName",
                    SqlDbType.NVarChar,
                    50).Value = userName;

                using (SqlDataReader reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new BarcodeUser
                    {
                        UserName = Convert.ToString(reader["UserName"]),
                        Password = Convert.ToString(reader["PassWord"]),
                        DepartmentId = reader["DepartmentId"] == DBNull.Value
                            ? (int?)null
                            : Convert.ToInt32(reader["DepartmentId"]),
                        IsAdmin = Convert.ToInt32(reader["IsAdmin"]),
                        IsResignation = Convert.ToInt32(reader["IsResignation"])
                    };
                }
            }
        }

        private static bool HasAddPermission(
            SqlConnection connection,
            string userName,
            int? departmentId,
            string menuId)
        {
            // 与原 Private.getPrivateByUserName 的行为一致：
            // 只有用户没有任何个人权限时，才回退到部门权限。
            if (HasAnyUserPermission(connection, userName))
            {
                return HasUserPermission(connection, userName, menuId);
            }

            return departmentId.HasValue
                && HasDepartmentPermission(connection, departmentId.Value, menuId);
        }

        private static bool HasAnyUserPermission(
            SqlConnection connection,
            string userName)
        {
            const string sql = @"
select top 1 1
from dbo.tb_private
where username = @UserName";

            return ExistsPermission(connection, sql, command =>
            {
                command.Parameters.Add(
                    "@UserName",
                    SqlDbType.NVarChar,
                    50).Value = userName;
            });
        }

        private static bool HasUserPermission(
            SqlConnection connection,
            string userName,
            string menuId)
        {
            const string sql = @"
select top 1 1
from dbo.tb_private
where username = @UserName
  and menuid = @MenuId
  and padd > 0";

            return ExistsPermission(connection, sql, command =>
            {
                command.Parameters.Add(
                    "@UserName",
                    SqlDbType.NVarChar,
                    50).Value = userName;
                command.Parameters.Add(
                    "@MenuId",
                    SqlDbType.NVarChar,
                    10).Value = menuId ?? string.Empty;
            });
        }

        private static bool HasDepartmentPermission(
            SqlConnection connection,
            int departmentId,
            string menuId)
        {
            const string sql = @"
select top 1 1
from dbo.tb_privatedepartment
where DepartMentId = @DepartmentId
  and menuid = @MenuId
  and padd > 0";

            return ExistsPermission(connection, sql, command =>
            {
                command.Parameters.Add(
                    "@DepartmentId",
                    SqlDbType.Int).Value = departmentId;
                command.Parameters.Add(
                    "@MenuId",
                    SqlDbType.NVarChar,
                    50).Value = menuId ?? string.Empty;
            });
        }

        private static bool ExistsPermission(
            SqlConnection connection,
            string sql,
            Action<SqlCommand> addParameters)
        {
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                addParameters(command);
                return command.ExecuteScalar() != null;
            }
        }

        private sealed class BarcodeUser
        {
            public string UserName { get; set; }

            public string Password { get; set; }

            public int? DepartmentId { get; set; }

            public int IsAdmin { get; set; }

            public int IsResignation { get; set; }
        }
    }
}
