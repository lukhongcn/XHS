using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BarcodeDesigner
{
    public sealed class LoginForm : Form
    {
        private readonly TextBox userNameTextBox = new TextBox();
        private readonly TextBox passwordTextBox = new TextBox();
        private readonly ComboBox customerComboBox = new ComboBox();
        private readonly Label messageLabel = new Label();
        private readonly Button loginButton = new Button();
        private readonly List<BarcodeCustomerProfile> customerProfiles;
        private readonly LoginSettingsStore loginSettingsStore = new LoginSettingsStore();
        private readonly BarcodeDesignerLoginService loginService = new BarcodeDesignerLoginService();
        private LoginSettings rememberedLoginSettings;

        public string LoginUserName { get; private set; }
        public BarcodeCustomerProfile SelectedCustomer { get; private set; }

        public LoginForm()
        {
            Text = "BarcodeDesigner 登录";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(390, 260);

            string configFile = ConfigurationManager.AppSettings["BarcodeCustomerConfigFile"];
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configFile ?? string.Empty);
            try
            {
                customerProfiles = BarcodeCustomerProfileLoader.Load(configPath);
            }
            catch (Exception ex)
            {
                customerProfiles = new List<BarcodeCustomerProfile>();
                messageLabel.Text = ex.Message;
                loginButton.Enabled = false;
            }

            Label customerLabel = new Label { AutoSize = true, Text = "客　　户：", Location = new Point(42, 38) };
            customerComboBox.Location = new Point(125, 34);
            customerComboBox.Size = new Size(210, 23);
            customerComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            customerComboBox.DisplayMember = "CustomerName";
            customerComboBox.DataSource = customerProfiles;
            customerComboBox.SelectedIndexChanged += CustomerComboBox_SelectedIndexChanged;

            Label userNameLabel = new Label { AutoSize = true, Text = "员工编号：", Location = new Point(42, 78) };
            userNameTextBox.Location = new Point(125, 74);
            userNameTextBox.Size = new Size(210, 23);

            Label passwordLabel = new Label { AutoSize = true, Text = "密　　码：", Location = new Point(42, 118) };
            passwordTextBox.Location = new Point(125, 114);
            passwordTextBox.Size = new Size(210, 23);
            passwordTextBox.PasswordChar = '*';

            loginButton.Text = "登录";
            loginButton.Location = new Point(125, 160);
            loginButton.Size = new Size(95, 30);
            loginButton.Click += LoginButton_Click;

            Button cancelButton = new Button { Text = "取消", Location = new Point(240, 160), Size = new Size(95, 30), DialogResult = DialogResult.Cancel };
            messageLabel.AutoSize = false;
            messageLabel.ForeColor = Color.Firebrick;
            messageLabel.Location = new Point(42, 205);
            messageLabel.Size = new Size(305, 45);

            AcceptButton = loginButton;
            CancelButton = cancelButton;
            Controls.AddRange(new Control[]
            {
                customerLabel, customerComboBox, userNameLabel, userNameTextBox, passwordLabel, passwordTextBox,
                loginButton, cancelButton, messageLabel
            });
            Shown += LoginForm_Shown;
        }

        private void LoginForm_Shown(object sender, EventArgs e)
        {
            rememberedLoginSettings = loginSettingsStore.Load();

            if (!string.IsNullOrWhiteSpace(rememberedLoginSettings.LastCustomerAbbr))
            {
                BarcodeCustomerProfile rememberedCustomer = customerProfiles.FirstOrDefault(
                    item => string.Equals(
                        item.CustomerAbbr,
                        rememberedLoginSettings.LastCustomerAbbr,
                        StringComparison.OrdinalIgnoreCase));
                if (rememberedCustomer != null)
                {
                    customerComboBox.SelectedItem = rememberedCustomer;
                }
            }

            LoadRememberedCredentialsForSelectedCustomer();
        }

        private void CustomerComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadRememberedCredentialsForSelectedCustomer();
        }

        private void LoadRememberedCredentialsForSelectedCustomer()
        {
            if (rememberedLoginSettings == null)
            {
                return;
            }

            BarcodeCustomerProfile selectedCustomer = customerComboBox.SelectedItem as BarcodeCustomerProfile;
            LoginAccountSettings account = null;
            if (selectedCustomer != null && rememberedLoginSettings.Accounts != null)
            {
                foreach (LoginAccountSettings item in rememberedLoginSettings.Accounts)
                {
                    if (item != null
                        && string.Equals(
                            (item.CustomerAbbr ?? string.Empty).Trim(),
                            (selectedCustomer.CustomerAbbr ?? string.Empty).Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        account = item;
                        break;
                    }
                }
            }

            userNameTextBox.Text = account == null ? string.Empty : account.UserName ?? string.Empty;
            passwordTextBox.Text = account == null
                ? string.Empty
                : loginSettingsStore.DecryptPassword(account.EncryptedPassword);
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            string userName = (userNameTextBox.Text ?? string.Empty).Trim();
            string password = passwordTextBox.Text ?? string.Empty;
            BarcodeCustomerProfile selectedCustomer = customerComboBox.SelectedItem as BarcodeCustomerProfile;
            if (selectedCustomer == null)
            {
                messageLabel.Text = "请选择客户。";
                return;
            }

            string message;
            if (!TryLogin(userName, password, selectedCustomer.MenuId, out message))
            {
                messageLabel.Text = message;
                passwordTextBox.SelectAll();
                passwordTextBox.Focus();
                return;
            }

            LoginUserName = userName;
            SelectedCustomer = selectedCustomer;
            try
            {
                loginSettingsStore.Save(userName, password, selectedCustomer.CustomerAbbr);
            }
            catch
            {
                // 保存登录信息失败不影响本次登录。
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private bool TryLogin(string userName, string password, string menuId, out string message)
        {
            return loginService.TryLogin(userName, password, menuId, out message);
        }
    }
}
