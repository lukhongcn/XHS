using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal sealed class MainForm : Form
{
    private const uint ExecutionStateContinuous = 0x80000000;
    private const uint ExecutionStateSystemRequired = 0x00000001;
    private const uint ScClose = 0xF060;
    private const uint MfByCommand = 0x00000000;
    private const uint MfGrayed = 0x00000001;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint executionState);

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr windowHandle, bool revert);

    [DllImport("user32.dll")]
    private static extern int EnableMenuItem(IntPtr menuHandle, uint itemId, uint enable);

    private readonly TextBox serverPath = new TextBox();
    private readonly Label serverPathLabel = new Label { Text = "Server 程序", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly TextBox ip = new TextBox { Text = "127.0.0.1" };
    private readonly NumericUpDown db = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = 1 };
    private readonly NumericUpDown serverLength = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = 256 };
    private readonly NumericUpDown stopHeartbeatAfterSeconds = new NumericUpDown { Minimum = 0, Maximum = 86400, Value = 0 };
    private readonly NumericUpDown offset = new NumericUpDown { Minimum = 0, Maximum = 65535, Value = 8 };
    private readonly NumericUpDown readLength = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = 8 };
    private readonly Label plcHeartbeatValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label interactionValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label readPermissionValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label saveStatusValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label saveFailureValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label barcodeValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label mesHeartbeatValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label partProcessResultValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label partProcessFailureValue = new Label { Text = "PLC寄存器中的值：--", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label barcodeCheckValue = new Label { Text = "检测 --", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label plcResultStatus = new Label { Text = "PLCResult：等待处理", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label communicationStatusValue = new Label { Text = "通讯状态：未启动", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Timer plcValueTimer = new Timer { Interval = 500 };
    private readonly S7Help s7Help = new S7Help();
    private readonly TextBox log = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both };
    private readonly TextBox plcResultLog = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both };
    private readonly string configuredHeartbeatConfigPath;
    private readonly string configuredModuleId;
    private readonly string configuredIp;
    private readonly NotifyIcon trayIcon;
    private readonly ToolStripMenuItem trayStatusMenuItem;
    private Process serverProcess;
    private StreamWriter heartbeatLogWriter;
    private readonly object heartbeatLogSync = new object();
    private ToolStripMenuItem testMenu;
    private ToolStripMenuItem readTestMenu;
    private Button rawReadWriteTestButton;
    private Button startServerButton;
    private Button stopServerButton;
    private bool configuredTestMode;
    private bool heartbeatWarningShown;
    private string lastPlcResultWarning;
    private PlcConfig displayTarget;
    private string displayConfigurationError;

    public MainForm(string configPath)
        : this(configPath, null, null)
    {
    }

    public MainForm(string configPath, string moduleId, string ipAddress)
    {
        configuredHeartbeatConfigPath = string.IsNullOrWhiteSpace(configPath)
            ? null
            : Path.GetFullPath(configPath);
        configuredModuleId = string.IsNullOrWhiteSpace(moduleId) ? null : moduleId.Trim();
        configuredIp = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim();
        Text = "S7client";
        Icon = LoadApplicationIcon();
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 620);
        Size = new Size(1080, 700);
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        trayStatusMenuItem = new ToolStripMenuItem("正在读取 PLC 状态…") { Enabled = false };
        trayIcon = new NotifyIcon
        {
            Icon = Icon,
            Text = "S7client",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu()
        };
        trayIcon.DoubleClick += (sender, args) => ShowMainWindow();
        configuredTestMode = ReadConfiguredTestMode();
        BuildLayout();
        BuildMenu();
        serverPath.Text = FindServerExecutable();
        SetServerControlsVisible(configuredTestMode);
        PreventSystemSleep();
        plcValueTimer.Tick += ReadHeartbeatValues;
        plcValueTimer.Start();
        FormClosing += (sender, args) =>
        {
            if (args.CloseReason == CloseReason.UserClosing
                || args.CloseReason == CloseReason.ApplicationExitCall
                || args.CloseReason == CloseReason.None)
            {
                args.Cancel = true;
                HideToTray();
                return;
            }

            plcValueTimer.Stop();
            StopHeartbeatMonitor();
            StopBarcodeMonitor();
            s7Help.Dispose();
            StopServer();
            RestoreSystemSleep();
        };
        FormClosed += (sender, args) => trayIcon.Dispose();
        Shown += (sender, args) => DisableCloseButton();
        Shown += (sender, args) => StartHeartbeatMonitor(sender, args);
        Shown += (sender, args) => StartBarcodeMonitor(sender, args);
        Shown += (sender, args) => HideToTray();
    }

    private static Icon LoadApplicationIcon()
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "s7client.ico");
        return File.Exists(iconPath) ? new Icon(iconPath) : SystemIcons.Application;
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("显示 S7client", null, (sender, args) => ShowMainWindow());
        menu.Items.Add("隐藏窗口", null, (sender, args) => HideToTray());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(trayStatusMenuItem);
        return menu;
    }

    private void ShowMainWindow()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
        trayIcon.Visible = true;
    }

    private void UpdateTrayStatus(string status)
    {
        string target = displayTarget == null || string.IsNullOrWhiteSpace(displayTarget.Ip)
            ? "未配置 PLC"
            : "PLC " + displayTarget.Ip;
        string text = target + "：" + (status ?? "等待启动");
        if (text.Length > 63) text = text.Substring(0, 63);
        trayIcon.Text = text;
        trayStatusMenuItem.Text = text;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DisableCloseButton();
    }

    private void DisableCloseButton()
    {
        IntPtr systemMenu = GetSystemMenu(Handle, false);
        if (systemMenu != IntPtr.Zero)
            EnableMenuItem(systemMenu, ScClose, MfByCommand | MfGrayed);
    }

    private static void PreventSystemSleep()
    {
        SetThreadExecutionState(ExecutionStateContinuous | ExecutionStateSystemRequired);
    }

    private static void RestoreSystemSleep()
    {
        SetThreadExecutionState(ExecutionStateContinuous);
    }

    private void BuildMenu()
    {
        var menu = new MenuStrip();
        testMenu = new ToolStripMenuItem("测试") { Enabled = false };
        var stopPlcHeartbeat = new ToolStripMenuItem("PLC心跳停止");
        stopPlcHeartbeat.Click += RunStopPlcHeartbeatTest;
        var barcodeRequest = new ToolStripMenuItem("发起条码请求");
        barcodeRequest.Click += RunBarcodeRequestTest;
        var allowReadTest = new ToolStripMenuItem("允许读取测试");
        allowReadTest.Click += RunAllowReadTest;
        readTestMenu = new ToolStripMenuItem("读取");
        readTestMenu.Enabled = false;
        readTestMenu.Click += RunReadTest;
        testMenu.DropDownItems.Add(stopPlcHeartbeat);
        testMenu.DropDownItems.Add(barcodeRequest);
        testMenu.DropDownItems.Add(allowReadTest);
        testMenu.DropDownItems.Add(readTestMenu);
        menu.Items.Add(testMenu);
        MainMenuStrip = menu;
        Controls.Add(menu);
        menu.BringToFront();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        root.Controls.Add(BuildControlPanel(), 0, 0);

        var logSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 150,
            FixedPanel = FixedPanel.Panel1
        };
        var communicationLogGroup = new GroupBox { Text = "心跳监控 / 通信日志", Dock = DockStyle.Fill, Padding = new Padding(8) };
        log.Dock = DockStyle.Fill;
        communicationLogGroup.Controls.Add(log);
        logSplit.Panel1.Controls.Add(communicationLogGroup);

        var plcResultLogGroup = new GroupBox { Text = "PLCResult 处理日志", Dock = DockStyle.Fill, Padding = new Padding(8) };
        plcResultLog.Dock = DockStyle.Fill;
        plcResultLogGroup.Controls.Add(plcResultLog);
        logSplit.Panel2.Controls.Add(plcResultLogGroup);
        root.Controls.Add(logSplit, 0, 1);
        Controls.Add(root);
    }

    private Control BuildControlPanel()
    {
        var group = new GroupBox { Text = "S7 通信与 PLC 状态", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 7 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11));
        for (int i = 0; i < 7; i++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        panel.Controls.Add(serverPathLabel, 0, 0);
        serverPath.Dock = DockStyle.Fill;
        serverPath.ReadOnly = true;
        panel.Controls.Add(serverPath, 1, 0);
        panel.SetColumnSpan(serverPath, 3);
        startServerButton = new Button { Text = "启动 Server", Dock = DockStyle.Fill };
        startServerButton.Click += StartServer;
        panel.Controls.Add(startServerButton, 4, 0);
        stopServerButton = new Button { Text = "停止 Server", Dock = DockStyle.Fill };
        stopServerButton.Click += (sender, args) => StopServer();
        panel.Controls.Add(stopServerButton, 5, 0);

        panel.Controls.Add(new Label { Text = "PLC 地址", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        ip.Dock = DockStyle.Fill;
        ip.ReadOnly = true;
        panel.Controls.Add(ip, 1, 1);
        panel.SetColumnSpan(ip, 3);
        panel.Controls.Add(new Label { Text = "S7 端口：102（固定）", AutoSize = true, Anchor = AnchorStyles.Left }, 4, 1);
        panel.SetColumnSpan(panel.GetControlFromPosition(4, 1), 2);

        panel.Controls.Add(new Label { Text = "PLC 心跳", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        panel.Controls.Add(new Label { Text = "DB50.266.0", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 2);
        panel.Controls.Add(plcHeartbeatValue, 2, 2);
        panel.Controls.Add(new Label { Text = "条码检测请求", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 2);
        panel.Controls.Add(new Label { Text = "DB50.266.1", AutoSize = true, Anchor = AnchorStyles.Left }, 4, 2);
        panel.Controls.Add(interactionValue, 5, 2);

        panel.Controls.Add(new Label { Text = "允许读取", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        panel.Controls.Add(new Label { Text = "DB50.266.4", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 3);
        panel.Controls.Add(readPermissionValue, 2, 3);
        panel.Controls.Add(new Label { Text = "MES反馈条码 OK", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 3);
        panel.Controls.Add(new Label { Text = "DB50.266.2", AutoSize = true, Anchor = AnchorStyles.Left }, 4, 3);
        panel.Controls.Add(partProcessResultValue, 5, 3);

        panel.Controls.Add(new Label { Text = "MES反馈条码 NG", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        panel.Controls.Add(new Label { Text = "DB50.266.3", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 4);
        panel.Controls.Add(partProcessFailureValue, 2, 4);
        panel.Controls.Add(new Label { Text = "条码", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 4);
        panel.Controls.Add(new Label { Text = "DB50.2.0", AutoSize = true, Anchor = AnchorStyles.Left }, 4, 4);
        panel.Controls.Add(barcodeValue, 5, 4);

        panel.Controls.Add(new Label { Text = "MES 心跳", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
        panel.Controls.Add(new Label { Text = "DB50.266.7", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 5);
        panel.Controls.Add(mesHeartbeatValue, 2, 5);
        panel.Controls.Add(new Label { Text = "条码检测状态", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 5);
        panel.Controls.Add(barcodeCheckValue, 4, 5);
        panel.SetColumnSpan(barcodeCheckValue, 2);

        panel.Controls.Add(new Label { Text = "PLCResult 状态", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 6);
        panel.Controls.Add(plcResultStatus, 1, 6);
        panel.SetColumnSpan(plcResultStatus, 2);
        panel.Controls.Add(communicationStatusValue, 3, 6);
        panel.SetColumnSpan(communicationStatusValue, 3);

        group.Controls.Add(panel);
        return group;
    }

    private Control BuildHostPanel()
    {
        var group = new GroupBox { Text = "上位机", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 4 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        panel.Controls.Add(new Label { Text = "Server 程序", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        serverPath.Dock = DockStyle.Fill;
        serverPath.ReadOnly = true;
        panel.Controls.Add(serverPath, 1, 0);
        panel.Controls.Add(new Label { Text = "S7端口：102（固定）", AutoSize = true, Anchor = AnchorStyles.Left }, 2, 0);

        panel.Controls.Add(new Label { Text = "Server 控制", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        var start = new Button { Text = "启动 Server", Dock = DockStyle.Fill };
        start.Click += StartServer;
        panel.Controls.Add(start, 1, 1);
        var stop = new Button { Text = "停止 Server", Dock = DockStyle.Fill };
        stop.Click += (sender, args) => StopServer();
        panel.Controls.Add(stop, 2, 1);

        panel.Controls.Add(new Label { Text = "位", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        panel.Controls.Add(new Label { Text = "MES心跳 DB50.266.7", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 2);
        panel.Controls.Add(mesHeartbeatValue, 2, 2);

        panel.Controls.Add(new Label { Text = "条码检测", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        panel.Controls.Add(barcodeCheckValue, 1, 3);
        panel.SetColumnSpan(barcodeCheckValue, 2);
        group.Controls.Add(panel);
        return group;
    }

    private Control BuildPlcPanel()
    {
        var group = new GroupBox { Text = "PLC", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 13 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        for (int i = 0; i < 13; i++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        panel.Controls.Add(new Label { Text = "PLC 地址", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        ip.Dock = DockStyle.Fill;
        ip.ReadOnly = true;
        panel.Controls.Add(ip, 1, 0);
        panel.Controls.Add(new Label { Text = "S7端口：102（固定）", AutoSize = true, Anchor = AnchorStyles.Left }, 2, 0);

        panel.Controls.Add(new Label { Text = "位", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        panel.Controls.Add(new Label { Text = "PLC心跳 DB50.266.0", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 1);
        panel.Controls.Add(plcHeartbeatValue, 2, 1);

        panel.Controls.Add(new Label { Text = "位", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        panel.Controls.Add(new Label { Text = "条码检测请求 DB50.266.1", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 2);
        panel.Controls.Add(interactionValue, 2, 2);

        panel.Controls.Add(new Label { Text = "允许读取 DB50.266.4", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        panel.Controls.Add(new Label { Text = "MES允许取数据", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 3);
        panel.Controls.Add(readPermissionValue, 2, 3);

        panel.Controls.Add(new Label { Text = "MES反馈条码OK DB50.266.2", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        panel.Controls.Add(new Label { Text = "条码检测通过", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 4);
        panel.Controls.Add(partProcessResultValue, 2, 4);

        panel.Controls.Add(new Label { Text = "MES反馈条码NG DB50.266.3", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
        panel.Controls.Add(new Label { Text = "条码检测失败", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 5);
        panel.Controls.Add(partProcessFailureValue, 2, 5);

        panel.Controls.Add(new Label { Text = "条码", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 6);
        panel.Controls.Add(new Label { Text = "DB50.2.0", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 6);
        panel.Controls.Add(barcodeValue, 2, 6);

        panel.Controls.Add(new Label { Text = "PLC 地址块", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 7);
        db.Dock = DockStyle.Left;
        panel.Controls.Add(db, 1, 7);
        panel.Controls.Add(new Label { Text = "Rack 0 / Slot 1", AutoSize = true, Anchor = AnchorStyles.Left }, 2, 7);

        panel.Controls.Add(new Label { Text = "起始偏移", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 8);
        offset.Dock = DockStyle.Left;
        panel.Controls.Add(offset, 1, 8);
        panel.Controls.Add(new Label { Text = "字节", AutoSize = true, Anchor = AnchorStyles.Left }, 2, 8);

        panel.Controls.Add(new Label { Text = "读写长度", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 9);
        readLength.Dock = DockStyle.Left;
        panel.Controls.Add(readLength, 1, 9);
        rawReadWriteTestButton = new Button { Text = "连接并读写验证", Dock = DockStyle.Fill, Enabled = false };
        rawReadWriteTestButton.Click += RunTest;
        panel.Controls.Add(rawReadWriteTestButton, 2, 9);
        panel.SetRowSpan(rawReadWriteTestButton, 2);

        panel.Controls.Add(new Label { Text = "停止 PLC 心跳（秒）", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 10);
        stopHeartbeatAfterSeconds.Dock = DockStyle.Left;
        panel.Controls.Add(stopHeartbeatAfterSeconds, 1, 10);
        panel.Controls.Add(new Label { Text = "0 = 不停止", AutoSize = true, Anchor = AnchorStyles.Left }, 2, 10);

        panel.Controls.Add(new Label { Text = "MES写入心跳 DB50.266.7", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 11);
        panel.Controls.Add(mesHeartbeatValue, 1, 11);
        panel.SetColumnSpan(mesHeartbeatValue, 2);

        var heartbeatStatus = new Label { Text = "心跳监控：自动运行", AutoSize = true, Anchor = AnchorStyles.Left };
        panel.Controls.Add(heartbeatStatus, 0, 12);
        panel.Controls.Add(plcResultStatus, 1, 12);
        panel.SetColumnSpan(plcResultStatus, 2);
        group.Controls.Add(panel);
        return group;
    }

    private void StartServer(object sender, EventArgs args)
    {
        try
        {
            if (serverProcess != null && !serverProcess.HasExited) { WriteLog("Server 已在运行。"); return; }
            if (!File.Exists(serverPath.Text)) throw new FileNotFoundException("找不到 S7ServerSimulator.exe", serverPath.Text);
            string configPath = FindHeartbeatConfig();
            if (!File.Exists(configPath)) throw new FileNotFoundException("找不到 S7client.json", configPath);
            serverProcess = Process.Start(new ProcessStartInfo
            {
                FileName = serverPath.Text,
                Arguments = string.Format("--config \"{0}\" --stop-heartbeat-after-seconds {1}", configPath, (int)stopHeartbeatAfterSeconds.Value),
                WorkingDirectory = Path.GetDirectoryName(serverPath.Text),
                UseShellExecute = true
            });
            WriteLog("已启动 Server，等待其监听 TCP 102。PID=" + serverProcess.Id);
        }
        catch (Exception ex) { WriteLog("启动失败：" + ex.Message); }
    }

    private void RunStopPlcHeartbeatTest(object sender, EventArgs args)
    {
        if (!EnsureTestMode()) return;
        stopHeartbeatAfterSeconds.Value = 5;
        if (serverProcess != null && !serverProcess.HasExited)
        {
            StopServer();
            System.Threading.Thread.Sleep(200);
        }
        WriteLog("测试：Server 启动后 5 秒停止 PLC 心跳。");
        StartServer(sender, args);
    }

    private void RunBarcodeRequestTest(object sender, EventArgs args)
    {
        if (!EnsureTestMode()) return;
        string barcode = PromptBarcode();
        if (barcode == null) return;
        if (!s7Help.QueueTestBarcode(barcode, WriteLog)) WriteLog("条码测试未加入队列。");
    }

    private void RunAllowReadTest(object sender, EventArgs args)
    {
        if (!EnsureTestMode()) return;
        WriteLog("读取测试可直接使用；输入检测数据后才会置 DB50.266.4=1 发出保存请求。");
    }

    private void RunReadTest(object sender, EventArgs args)
    {
        if (!EnsureTestMode()) return;
        try
        {
            TestInput input = PromptTestInput();
            if (input == null) return;
            float testValue;
            if (!float.TryParse(input.RealValue, NumberStyles.Float, CultureInfo.InvariantCulture, out testValue))
                throw new InvalidOperationException("测试值必须是有效的 REAL 数值。");
            int detectionResult;
            if (!int.TryParse(input.DetectionResult, NumberStyles.Integer, CultureInfo.InvariantCulture, out detectionResult)
                || detectionResult < 0 || detectionResult > 2)
                throw new InvalidOperationException("检测结果必须输入 0、1 或 2。");

            if (!s7Help.QueueTestRead(testValue, detectionResult, WriteLog)) WriteLog("读取测试未加入队列。");
        }
        catch (Exception ex)
        {
            WriteLog("读取测试失败：" + ex.Message);
            MessageBox.Show(this, ex.Message, "读取测试", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private string PromptBarcode()
    {
        using (var dialog = new Form { Text = "发起条码请求", StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(420, 125), FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false })
        {
            var label = new Label { Text = "请输入条码：", AutoSize = true, Location = new Point(15, 18) };
            var input = new TextBox { Location = new Point(15, 45), Width = 390 };
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(245, 82), Width = 75 };
            var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(330, 82), Width = 75 };
            dialog.Controls.AddRange(new Control[] { label, input, ok, cancel });
            dialog.AcceptButton = ok;
            dialog.CancelButton = cancel;
            return dialog.ShowDialog(this) == DialogResult.OK ? input.Text.Trim() : null;
        }
    }

    private TestInput PromptTestInput()
    {
        using (var dialog = new Form { Text = "读取测试", StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(440, 215), FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false })
        {
            var resultLabel = new Label { Text = "检测结果(0/1/2)：", AutoSize = true, Location = new Point(15, 15) };
            var resultInput = new TextBox { Location = new Point(145, 12), Width = 275, Text = "1" };
            var realLabel = new Label { Text = "请输入测试值(REAL)：", AutoSize = true, Location = new Point(15, 50) };
            var realInput = new TextBox { Location = new Point(145, 47), Width = 275 };
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(250, 155), Width = 80 };
            var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(340, 155), Width = 80 };
            dialog.Controls.AddRange(new Control[] { resultLabel, resultInput, realLabel, realInput, ok, cancel });
            dialog.AcceptButton = ok;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) != DialogResult.OK) return null;
            return new TestInput { RealValue = realInput.Text.Trim(), DetectionResult = resultInput.Text.Trim() };
        }
    }

    private void StopServer()
    {
        try
        {
            if (serverProcess == null || serverProcess.HasExited) return;
            serverProcess.CloseMainWindow();
            if (!serverProcess.WaitForExit(2000)) serverProcess.Kill();
            WriteLog("Server 已停止。");
        }
        catch (Exception ex) { WriteLog("停止失败：" + ex.Message); }
        finally { if (serverProcess != null) serverProcess.Dispose(); serverProcess = null; }
    }

    private void RunTest(object sender, EventArgs args)
    {
        if (!EnsureTestMode()) return;
        if (!s7Help.QueueRawReadWriteTest((int)db.Value, (int)offset.Value, (int)readLength.Value, WriteLog))
            WriteLog("原始读写测试未加入队列。");
    }

    private bool EnsureTestMode()
    {
        if (s7Help.IsTestMode) return true;
        WriteLog("正式 PLC 模式禁止使用测试功能。");
        return false;
    }

    private void ReadHeartbeatValues(object sender, EventArgs args)
    {
        S7RuntimeSnapshot state = s7Help.GetSnapshot();
        if (!string.IsNullOrWhiteSpace(displayConfigurationError))
        {
            UpdateHeartbeatValues("PLC寄存器中的值：--", "PLC寄存器中的值：--", "PLC寄存器中的值：--",
                "PLC寄存器中的值：--", "PLC寄存器中的值：--", "PLC寄存器中的值：--", "PLC寄存器中的值：--",
                "PLC寄存器中的值：--", "PLC寄存器中的值：--", "配置错误：" + displayConfigurationError);
            ResetHeartbeatWarning();
            UpdateTrayStatus("配置错误");
            return;
        }
        if (displayTarget == null || !state.TcpConnected || !state.Flags.HasValue)
        {
            UpdateHeartbeatValues("PLC寄存器中的值：--", "PLC寄存器中的值：--", "PLC寄存器中的值：--",
                "PLC寄存器中的值：--", "PLC寄存器中的值：--", "PLC寄存器中的值：--", "PLC寄存器中的值：--",
                "PLC寄存器中的值：--", "PLC寄存器中的值：--", displayTarget == null ? "通讯状态：等待启动" : "通讯状态：离线");
            if (displayTarget != null && !string.Equals(state.ConnectionState, "Stopped", StringComparison.OrdinalIgnoreCase))
                ShowHeartbeatWarning("PLC=" + displayTarget.Ip + " 通讯状态：离线；" + (state.LastError ?? "等待连接"));
            UpdateTrayStatus(displayTarget == null ? "等待启动" : "通讯离线");
            return;
        }

        byte flags = state.Flags.Value;
        const string value = "PLC寄存器中的值：";
        UpdateHeartbeatValues(
            value + ((flags & (1 << displayTarget.PlcHeartbeatBit)) != 0 ? "1" : "0"),
            value + ((flags & (1 << displayTarget.Interaction.Bit)) != 0 ? "1" : "0"),
            value + ((flags & (1 << displayTarget.ReadPermission.Bit)) != 0 ? "1" : "0"),
            value + ((flags & (1 << displayTarget.SaveStatus.Bit)) != 0 ? "1" : "0"),
            value + ((flags & (1 << displayTarget.SaveFailure.Bit)) != 0 ? "1" : "0"),
            value + (state.Barcode ?? "--"),
            value + ((flags & (1 << displayTarget.MesHeartbeatBit)) != 0 ? "1" : "0"),
            value + ((flags & (1 << displayTarget.PartProcessResult.Bit)) != 0 ? "1" : "0"),
            value + ((flags & (1 << displayTarget.PartProcessFailure.Bit)) != 0 ? "1" : "0"),
            "IP=" + displayTarget.Ip + "，TCP=" + (state.TcpConnected ? "正常" : "断开")
                + "，PLC心跳=" + (state.PlcHeartbeatStatus ?? (state.PlcHeartbeatHealthy ? "正常" : "异常"))
                + "，MES=" + state.MesBusinessStatus
                + "，连接代次=" + state.ConnectionGeneration
                + "，最近通讯=" + (state.LastSuccessfulCommunicationUtc.HasValue
                    ? state.LastSuccessfulCommunicationUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "--"));
        if (!state.TcpConnected || string.Equals(state.PlcHeartbeatStatus, "超时", StringComparison.OrdinalIgnoreCase))
            ShowHeartbeatWarning("PLC=" + displayTarget.Ip + " 通讯或 PLC 心跳异常；" + (state.LastError ?? state.PlcHeartbeatStatus));
        else if (state.PlcHeartbeatHealthy)
            ResetHeartbeatWarning();
        UpdateTrayStatus(state.TcpConnected && state.PlcHeartbeatHealthy ? "通讯正常" : "通讯异常");
    }

    private void UpdateHeartbeatValues(string plcValue, string interaction, string readPermission, string saveStatus, string saveFailure, string barcode, string mesValue, string partProcessResult, string partProcessFailure, string status)
    {
        if (IsDisposed) return;
        plcHeartbeatValue.Text = plcValue;
        interactionValue.Text = interaction;
        readPermissionValue.Text = readPermission;
        saveStatusValue.Text = saveStatus;
        saveFailureValue.Text = saveFailure;
        string barcodeResult = partProcessResult.EndsWith("1", StringComparison.Ordinal)
            ? "成功"
            : partProcessFailure.EndsWith("1", StringComparison.Ordinal) ? "失败" : "未反馈";
        barcodeValue.Text = barcode + "；条码检测：" + barcodeResult;
        mesHeartbeatValue.Text = mesValue;
        partProcessResultValue.Text = partProcessResult;
        partProcessFailureValue.Text = partProcessFailure;
        communicationStatusValue.Text = status;
        bool testEnabled = s7Help.IsTestMode;
        if (testMenu != null) testMenu.Enabled = testEnabled;
        if (readTestMenu != null) readTestMenu.Enabled = testEnabled;
        if (rawReadWriteTestButton != null) rawReadWriteTestButton.Enabled = testEnabled;
        SetServerControlsVisible(testEnabled);
    }

    private void SetServerControlsVisible(bool visible)
    {
        serverPathLabel.Visible = visible;
        serverPath.Visible = visible;
        if (startServerButton != null) startServerButton.Visible = visible;
        if (stopServerButton != null) stopServerButton.Visible = visible;
    }

    private bool ReadConfiguredTestMode()
    {
        try
        {
            string configPath = FindHeartbeatConfig();
            if (!File.Exists(configPath)) return false;
            HeartbeatConfig config = s7Help.ReadHeartbeatConfig(configPath);
            return config != null && config.TestMode;
        }
        catch
        {
            return false;
        }
    }

    private void StartHeartbeatMonitor(object sender, EventArgs args)
    {
        try
        {
            if (s7Help.IsHeartbeatMonitoring)
            {
                WriteLog("心跳监控已在运行。");
                return;
            }

            string configPath = FindHeartbeatConfig();
            if (!File.Exists(configPath)) throw new FileNotFoundException("找不到 S7client.json", configPath);

            heartbeatWarningShown = false;
            log.BackColor = SystemColors.Window;
            try
            {
                HeartbeatConfig displayConfig = s7Help.ReadHeartbeatConfig(configPath, !string.IsNullOrWhiteSpace(configuredIp));
                if (displayConfig.Plc == null || displayConfig.Plc.Length != 1)
                    throw new InvalidDataException("生产运行时必须且只能配置一台 PLC。 ");
                displayTarget = displayConfig.Plc[0];
                if (!string.IsNullOrWhiteSpace(configuredModuleId)) displayTarget.ModuleId = configuredModuleId;
                if (!string.IsNullOrWhiteSpace(configuredIp)) displayTarget.Ip = configuredIp;
                ip.Text = displayTarget.Ip;
                displayConfigurationError = null;
            }
            catch (Exception configException)
            {
                displayTarget = null;
                displayConfigurationError = configException.Message;
                throw;
            }
            string logDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logDirectory);
            string logPath = Path.Combine(logDirectory, "heartbeat-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
            heartbeatLogWriter = new StreamWriter(logPath, false) { AutoFlush = true };

            s7Help.StartHeartbeatMonitor(configPath, configuredModuleId, configuredIp,
                WriteHeartbeatLog, WriteHeartbeatLog);
            WriteHeartbeatLog("心跳监控已启动，日志文件：" + logPath);
        }
        catch (Exception ex)
        {
            WriteLog("启动心跳监控失败：" + ex.Message);
            CloseHeartbeatLogWriter();
        }
    }

    private void StartBarcodeMonitor(object sender, EventArgs args)
    {
        try
        {
            if (s7Help.IsBarcodeMonitoring) return;
            string configPath = FindHeartbeatConfig();
            s7Help.StartBarcodeMonitor(configPath, configuredModuleId, configuredIp,
                WriteHeartbeatLog, WriteHeartbeatLog);
            WriteHeartbeatLog("条码监控线程已启动。");
        }
        catch (Exception ex)
        {
            WriteLog("启动条码监控失败：" + ex.Message);
        }
    }

    private void StopHeartbeatMonitor()
    {
        try
        {
            s7Help.StopHeartbeatMonitor();
            if (!s7Help.IsHeartbeatMonitoring && !s7Help.IsBarcodeMonitoring)
                WriteHeartbeatLog("心跳监控已停止。");
        }
        catch (Exception ex) { WriteLog("停止心跳监控失败：" + ex.Message); }
        finally
        {
            if (!s7Help.IsHeartbeatMonitoring && !s7Help.IsBarcodeMonitoring)
                CloseHeartbeatLogWriter();
        }
    }

    private void StopBarcodeMonitor()
    {
        try
        {
            s7Help.StopBarcodeMonitor();
            if (!s7Help.IsBarcodeMonitoring) WriteHeartbeatLog("条码监控线程已停止。");
        }
        catch (Exception ex) { WriteLog("停止条码监控失败：" + ex.Message); }
    }

    private void WriteHeartbeatLog(string message)
    {
        if (message == null) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(WriteHeartbeatLog), message); }
            catch (InvalidOperationException) { }
            return;
        }
        if (IsDisposed) return;
        if (message.Length > 4000) message = message.Substring(0, 4000) + " ...(truncated)";
        string line = DateTime.Now.ToString("HH:mm:ss") + " " + message;
        string logWriteError = null;
        lock (heartbeatLogSync)
        {
            if (heartbeatLogWriter != null)
            {
                try { heartbeatLogWriter.WriteLine(line); }
                catch (Exception ex)
                {
                    logWriteError = ex.ToString();
                    StreamWriter failedWriter = heartbeatLogWriter;
                    heartbeatLogWriter = null;
                    try { failedWriter.Dispose(); } catch { }
                }
            }
        }
        if (logWriteError != null) WriteLog("心跳日志文件写入失败，已停止文件写入但不影响通讯：" + logWriteError);
        WriteLog(message);
        UpdateBarcodeCheckResult(message);
        if (message.StartsWith("PLC_RESULT_PROCESS", StringComparison.OrdinalIgnoreCase))
            UpdatePLCResultStatus(message);
        if (message.StartsWith("PLC_RESULT_PROCESS", StringComparison.OrdinalIgnoreCase))
            ShowPLCResultWarning(message);
        if (message.IndexOf("STATUS=OK", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("PLC_HEARTBEAT_RECOVERED", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("PLC_HEARTBEAT_NORMAL", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("TCP_RECOVERED", StringComparison.OrdinalIgnoreCase) >= 0)
            ResetHeartbeatWarning();
        if (message.IndexOf("COMMUNICATION_FAULT", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("PLC_HEARTBEAT_TIMEOUT", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("TCP_DISCONNECTED", StringComparison.OrdinalIgnoreCase) >= 0)
            ShowHeartbeatWarning(message);
    }

    private void ShowPLCResultWarning(string message)
    {
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(ShowPLCResultWarning), message); }
            catch (InvalidOperationException) { }
            return;
        }
        if (IsDisposed || !IsPLCResultFailure(message) || string.Equals(lastPlcResultWarning, message, StringComparison.Ordinal)) return;
        lastPlcResultWarning = message;
        // PLCResult faults are notifications only. Do not block the WinForms
        // UI with a modal dialog while the PLC communication runtime continues.
        plcResultStatus.ForeColor = Color.Firebrick;
    }

    private void UpdatePLCResultStatus(string message)
    {
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(UpdatePLCResultStatus), message); }
            catch (InvalidOperationException) { }
            return;
        }
        if (IsDisposed) return;
        plcResultStatus.Text = message.IndexOf("成功", StringComparison.OrdinalIgnoreCase) >= 0
            ? "PLCResult：更新成功"
            : "PLCResult：" + message.Substring("PLC_RESULT_PROCESS".Length).Trim();
        plcResultStatus.ForeColor = IsPLCResultFailure(message) ? Color.Firebrick : Color.DarkGreen;
    }

    private static bool IsPLCResultFailure(string message)
    {
        return message.IndexOf("失败", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("error=", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("未找到", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("缺少", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void UpdateBarcodeCheckResult(string message)
    {
        const string valueMarker = "BARCODE_REQUEST value=";
        const string acceptedMarker = "BARCODE_REQUEST accepted, partno_id=";
        const string rejectedMarker = "BARCODE_REQUEST rejected, partno_id=";
        string displayText = null;

        int valueIndex = message.IndexOf(valueMarker, StringComparison.OrdinalIgnoreCase);
        if (valueIndex >= 0)
        {
            displayText = "检测 " + message.Substring(valueIndex + valueMarker.Length) + "...";
        }

        int acceptedIndex = message.IndexOf(acceptedMarker, StringComparison.OrdinalIgnoreCase);
        if (acceptedIndex >= 0)
        {
            displayText = "检测 " + ReadBarcodePartNoId(message, acceptedIndex + acceptedMarker.Length) + "成功";
        }

        int rejectedIndex = message.IndexOf(rejectedMarker, StringComparison.OrdinalIgnoreCase);
        if (rejectedIndex >= 0)
        {
            displayText = "检测 " + ReadBarcodePartNoId(message, rejectedIndex + rejectedMarker.Length) + "失败";
        }

        const string currentMarker = "BARCODE_REQUEST barcode=";
        int currentIndex = message.IndexOf(currentMarker, StringComparison.OrdinalIgnoreCase);
        if (currentIndex >= 0)
        {
            string currentText = message.Substring(currentIndex + currentMarker.Length);
            int commaIndex = currentText.IndexOf(',');
            string currentBarcode = (commaIndex >= 0 ? currentText.Substring(0, commaIndex) : currentText).Trim();
            int processIndex = currentText.IndexOf("processno=", StringComparison.OrdinalIgnoreCase);
            string processValue = processIndex < 0 ? string.Empty
                : currentText.Substring(processIndex + "processno=".Length);
            int processEnd = processValue.IndexOf(',');
            if (processEnd >= 0) processValue = processValue.Substring(0, processEnd);
            processValue = processValue.Trim();
            bool accepted = processIndex >= 0 && !string.IsNullOrWhiteSpace(processValue)
                && !processValue.Equals("未找到", StringComparison.OrdinalIgnoreCase);
            displayText = "检测 " + currentBarcode + (accepted ? "成功" : "失败");
        }

        if (displayText == null) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(SetBarcodeCheckText), displayText); }
            catch (InvalidOperationException) { }
            return;
        }
        SetBarcodeCheckText(displayText);
    }

    private static string ReadBarcodePartNoId(string message, int startIndex)
    {
        int commaIndex = message.IndexOf(',', startIndex);
        return (commaIndex >= 0 ? message.Substring(startIndex, commaIndex - startIndex) : message.Substring(startIndex)).Trim();
    }

    private void SetBarcodeCheckText(string text)
    {
        if (!IsDisposed) barcodeCheckValue.Text = text;
    }

    private void ShowHeartbeatWarning(string message)
    {
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(ShowHeartbeatWarning), message); }
            catch (InvalidOperationException) { }
            return;
        }
        if (IsDisposed || heartbeatWarningShown) return;
        heartbeatWarningShown = true;
        log.BackColor = Color.MistyRose;
        // The alarm is represented by the log and status color. A modal
        // MessageBox must not pause PLC heartbeats or automatic reconnects.
    }

    private void ResetHeartbeatWarning()
    {
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action(ResetHeartbeatWarning)); }
            catch (InvalidOperationException) { }
            return;
        }
        heartbeatWarningShown = false;
        log.BackColor = SystemColors.Window;
    }

    private void CloseHeartbeatLogWriter()
    {
        lock (heartbeatLogSync)
        {
            if (heartbeatLogWriter == null) return;
            heartbeatLogWriter.Dispose();
            heartbeatLogWriter = null;
        }
    }

    private void WriteLog(string message)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(WriteLog), message); }
            catch (InvalidOperationException) { }
            return;
        }
        TextBox targetLog = message.StartsWith("PLC_RESULT_PROCESS", StringComparison.OrdinalIgnoreCase)
            ? plcResultLog
            : log;
        string safeMessage = message ?? string.Empty;
        if (safeMessage.Length > 4000) safeMessage = safeMessage.Substring(0, 4000) + " ...(truncated)";
        try
        {
            targetLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + " " + safeMessage + Environment.NewLine);
            const int maxLogLength = 20000;
            if (targetLog.TextLength > maxLogLength)
            {
                targetLog.Select(0, targetLog.TextLength - maxLogLength);
                targetLog.SelectedText = string.Empty;
                targetLog.SelectionStart = targetLog.TextLength;
                targetLog.ScrollToCaret();
            }
        }
        catch (InvalidOperationException) { }
    }

    private string FindHeartbeatConfig()
    {
        if (!string.IsNullOrWhiteSpace(configuredHeartbeatConfigPath))
            return configuredHeartbeatConfigPath;

        string baseDir = AppContext.BaseDirectory;
        string[] candidates =
        {
            Path.Combine(baseDir, "S7client.json"),
            Path.Combine(baseDir, @"..\..\..\..\S7client\S7client.json")
        };
        return candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists) ?? candidates[0];
    }

    private static string FindServerExecutable()
    {
        DirectoryInfo directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !string.Equals(directory.Name, "S7Development", StringComparison.OrdinalIgnoreCase))
            directory = directory.Parent;

        if (directory != null)
            return Path.Combine(directory.FullName, "S7ServerSimulator", "bin", "Release", "S7ServerSimulator.exe");

        return Path.Combine(AppContext.BaseDirectory, "S7ServerSimulator.exe");
    }
}

internal sealed class TestInput
{
    public string RealValue { get; set; }
    public string DetectionResult { get; set; }
}
