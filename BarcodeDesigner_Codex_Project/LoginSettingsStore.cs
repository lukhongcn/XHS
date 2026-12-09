using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace BarcodeDesigner
{
    public sealed class LoginSettings
    {
        public string LastCustomerAbbr { get; set; }
        public List<LoginAccountSettings> Accounts { get; set; }
    }

    public sealed class LoginAccountSettings
    {
        public string CustomerAbbr { get; set; }
        public string UserName { get; set; }
        public string EncryptedPassword { get; set; }
    }

    public sealed class LegacyLoginSettings
    {
        public string UserName { get; set; }
        public string EncryptedPassword { get; set; }
        public string CustomerAbbr { get; set; }
    }

    public sealed class LoginSettingsStore
    {
        private readonly string filePath;
        private readonly JavaScriptSerializer serializer = new JavaScriptSerializer();

        public LoginSettingsStore()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BarcodeDesigner",
                "LoginSettings.json"))
        {
        }

        public LoginSettingsStore(string filePath)
        {
            this.filePath = filePath;
        }

        public LoginSettings Load()
        {
            if (!File.Exists(filePath))
            {
                return CreateEmptySettings();
            }

            try
            {
                string json = File.ReadAllText(filePath);
                LoginSettings settings = serializer.Deserialize<LoginSettings>(json);
                if (settings == null)
                {
                    return CreateEmptySettings();
                }

                EnsureAccounts(settings);
                if (settings.Accounts.Count == 0)
                {
                    LegacyLoginSettings legacySettings = serializer.Deserialize<LegacyLoginSettings>(json);
                    if (legacySettings != null
                        && !string.IsNullOrWhiteSpace(legacySettings.CustomerAbbr)
                        && (!string.IsNullOrWhiteSpace(legacySettings.UserName)
                            || !string.IsNullOrWhiteSpace(legacySettings.EncryptedPassword)))
                    {
                        settings.LastCustomerAbbr = legacySettings.CustomerAbbr;
                        settings.Accounts.Add(new LoginAccountSettings
                        {
                            CustomerAbbr = legacySettings.CustomerAbbr,
                            UserName = legacySettings.UserName ?? string.Empty,
                            EncryptedPassword = legacySettings.EncryptedPassword ?? string.Empty
                        });
                    }
                }

                return settings;
            }
            catch
            {
                return CreateEmptySettings();
            }
        }

        public void Save(string userName, string password, string customerAbbr)
        {
            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            LoginSettings settings = Load();
            EnsureAccounts(settings);

            string normalizedCustomerAbbr = (customerAbbr ?? string.Empty).Trim();
            LoginAccountSettings account = null;
            foreach (LoginAccountSettings item in settings.Accounts)
            {
                if (item != null
                    && string.Equals(
                        (item.CustomerAbbr ?? string.Empty).Trim(),
                        normalizedCustomerAbbr,
                        StringComparison.OrdinalIgnoreCase))
                {
                    account = item;
                    break;
                }
            }

            if (account == null)
            {
                account = new LoginAccountSettings();
                settings.Accounts.Add(account);
            }

            account.CustomerAbbr = normalizedCustomerAbbr;
            account.UserName = userName ?? string.Empty;
            account.EncryptedPassword = Encrypt(password ?? string.Empty);
            settings.LastCustomerAbbr = normalizedCustomerAbbr;

            File.WriteAllText(filePath, serializer.Serialize(settings), Encoding.UTF8);
        }

        public string DecryptPassword(string encryptedPassword)
        {
            if (string.IsNullOrWhiteSpace(encryptedPassword))
            {
                return string.Empty;
            }

            try
            {
                byte[] protectedBytes = Convert.FromBase64String(encryptedPassword);
                byte[] bytes = ProtectedData.Unprotect(
                    protectedBytes,
                    null,
                    DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string Encrypt(string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            byte[] protectedBytes = ProtectedData.Protect(
                bytes,
                null,
                DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(protectedBytes);
        }

        private static LoginSettings CreateEmptySettings()
        {
            return new LoginSettings
            {
                Accounts = new List<LoginAccountSettings>()
            };
        }

        private static void EnsureAccounts(LoginSettings settings)
        {
            if (settings.Accounts == null)
            {
                settings.Accounts = new List<LoginAccountSettings>();
            }
        }
    }
}
