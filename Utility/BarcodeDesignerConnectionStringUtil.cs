using System;
using System.Configuration;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace Utility
{
    /// <summary>
    /// BarcodeDesigner 数据库连接字符串读取工具。
    /// 桌面程序优先读取 Config/BarcodeDesignerConnection.json；
    /// 没有该文件时，兼容旧的 App.config/Web.config 读取方式。
    /// </summary>
    public static class BarcodeDesignerConnectionStringUtil
    {
        public const string ConnectionStringName = "MsSQLConnString";
        public const string LegacyAppSettingName = "MsSQLConnString";
        public const string UseSecurityConnectionStringAppSetting = "UseSecurityConnectionString";
        public const string UseJsonConnectionStringAppSetting = "UseJsonConnectionString";

        private const string JsonDirectoryName = "Config";
        private const string JsonFileName = "BarcodeDesignerConnection.json";

        [DataContract]
        private sealed class ConnectionConfig
        {
            [DataMember(Name = "Encrypted")]
            public bool Encrypted { get; set; }

            [DataMember(Name = "ConnectionString")]
            public string ConnectionString { get; set; }
        }

        public static string GetConnectionString()
        {
            string jsonPath = GetJsonPath();
            string useJson = ConfigurationManager.AppSettings[UseJsonConnectionStringAppSetting];
            bool useJsonConnection = !string.Equals(
                useJson,
                "false",
                StringComparison.OrdinalIgnoreCase);

            if (useJsonConnection && File.Exists(jsonPath))
            {
                return GetJsonConnectionString(jsonPath);
            }

            // 首次运行时从旧配置读取一次，并立即使用当前机器密钥保存加密配置。
            string legacyConnectionString = GetLegacyConnectionString();
            SaveEncryptedJson(jsonPath, legacyConnectionString);
            return legacyConnectionString;
        }

        private static string GetJsonConnectionString(string jsonPath)
        {
            ConnectionConfig config;
            try
            {
                string json = File.ReadAllText(jsonPath, Encoding.UTF8);
                config = DeserializeJson(json);
            }
            catch (Exception ex)
            {
                throw new ConfigurationErrorsException(
                    "无法读取 BarcodeDesignerConnection.json。",
                    ex);
            }

            if (config == null)
            {
                throw new ConfigurationErrorsException(
                    "BarcodeDesignerConnection.json 内容为空。");
            }

            if (config.Encrypted)
            {
                if (string.IsNullOrWhiteSpace(config.ConnectionString))
                {
                    throw new ConfigurationErrorsException(
                        "BarcodeDesignerConnection.json 未配置加密连接字符串。");
                }

                try
                {
                    byte[] protectedBytes = Convert.FromBase64String(config.ConnectionString);
                    byte[] clearBytes = ProtectedData.Unprotect(
                        protectedBytes,
                        null,
                        DataProtectionScope.LocalMachine);
                    return Encoding.UTF8.GetString(clearBytes);
                }
                catch (Exception ex)
                {
                    throw new ConfigurationErrorsException(
                        "BarcodeDesignerConnection.json 解密失败。请在当前机器重新初始化配置。",
                        ex);
                }
            }

            string clearConnectionString = config.ConnectionString;
            if (string.IsNullOrWhiteSpace(clearConnectionString))
            {
                // 空模板首次运行时，从旧配置迁移一次，避免把密码重复写入源码 JSON。
                clearConnectionString = GetLegacyConnectionString();
            }

            if (string.IsNullOrWhiteSpace(clearConnectionString))
            {
                throw new ConfigurationErrorsException(
                    "BarcodeDesignerConnection.json 未配置数据库连接字符串。");
            }

            SaveEncryptedJson(jsonPath, clearConnectionString);
            return clearConnectionString;
        }

        private static string GetLegacyConnectionString()
        {
            string enabled = ConfigurationManager.AppSettings[
                UseSecurityConnectionStringAppSetting];
            bool useSecureConnectionString = string.Equals(
                enabled,
                "true",
                StringComparison.OrdinalIgnoreCase);

            if (useSecureConnectionString)
            {
                ConnectionStringSettings secureConnectionString =
                    ConfigurationManager.ConnectionStrings[ConnectionStringName];
                if (secureConnectionString == null
                    || string.IsNullOrWhiteSpace(secureConnectionString.ConnectionString)
                    || secureConnectionString.ConnectionString.IndexOf(
                        "__SET_AND_PROTECT_ON_TARGET__",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    throw new ConfigurationErrorsException(
                        "已启用安全连接字符串，但未配置有效的 connectionStrings/MsSQLConnString。");
                }

                return secureConnectionString.ConnectionString;
            }

            string legacyConnectionString =
                ConfigurationManager.AppSettings[LegacyAppSettingName];
            if (string.IsNullOrWhiteSpace(legacyConnectionString))
            {
                throw new ConfigurationErrorsException(
                    "未配置数据库连接字符串。");
            }

            return legacyConnectionString;
        }

        private static string GetJsonPath()
        {
            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                JsonDirectoryName,
                JsonFileName);
        }

        private static void SaveEncryptedJson(
            string jsonPath,
            string connectionString)
        {
            byte[] clearBytes = Encoding.UTF8.GetBytes(connectionString);
            byte[] protectedBytes = ProtectedData.Protect(
                clearBytes,
                null,
                DataProtectionScope.LocalMachine);

            ConnectionConfig encryptedConfig = new ConnectionConfig
            {
                Encrypted = true,
                ConnectionString = Convert.ToBase64String(protectedBytes)
            };

            string directory = Path.GetDirectoryName(jsonPath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temporaryPath = jsonPath + ".tmp." + Guid.NewGuid().ToString("N");
            try
            {
                string json = SerializeJson(encryptedConfig);
                File.WriteAllText(
                    temporaryPath,
                    json,
                    new UTF8Encoding(false));

                if (File.Exists(jsonPath))
                {
                    File.Replace(temporaryPath, jsonPath, null);
                }
                else
                {
                    File.Move(temporaryPath, jsonPath);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static ConnectionConfig DeserializeJson(string json)
        {
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                DataContractJsonSerializer serializer =
                    new DataContractJsonSerializer(typeof(ConnectionConfig));
                return serializer.ReadObject(stream) as ConnectionConfig;
            }
        }

        private static string SerializeJson(ConnectionConfig config)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                DataContractJsonSerializer serializer =
                    new DataContractJsonSerializer(typeof(ConnectionConfig));
                serializer.WriteObject(stream, config);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
    }
}
