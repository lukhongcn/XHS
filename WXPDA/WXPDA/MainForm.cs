using System.Drawing.Drawing2D;
using System.Globalization;

namespace WXPDA;

public sealed class MainForm : Form
{
    private const string InboundOperation = "扫码入库";

    private static readonly Color Navy = Color.FromArgb(24, 40, 72);
    private static readonly Color Blue = Color.FromArgb(36, 108, 214);
    private static readonly Color PaleBlue = Color.FromArgb(235, 243, 255);
    private static readonly Color Border = Color.FromArgb(218, 225, 235);
    private static readonly Color PageBackground = Color.FromArgb(245, 247, 249);
    private static readonly Color HeadingBlue = Color.FromArgb(34, 113, 174);
    private static readonly Color InputYellow = Color.FromArgb(255, 251, 220);
    private static readonly Color InputGold = Color.FromArgb(245, 171, 0);
    private static readonly Color SuccessBackground = Color.FromArgb(228, 246, 234);

    private readonly TextBox barcodeInput = new();
    private readonly Label statusLabel = new();
    private readonly Label clockLabel = new();
    private readonly ListBox operationHistory = new();
    private readonly DataGridView scanResultsGrid = new();
    private readonly System.Windows.Forms.Timer clockTimer = new();
    private readonly Dictionary<string, Button> menuButtons = new();
    private readonly WxpdaPartMasterService partMasterService = new();
    private readonly WxpdaFailureService failureService = new();
    private readonly WxpdaScanService scanService = new();
    private readonly Button startProcessingButton = new();
    private readonly List<WxpdaScanDraft> scanDrafts = new();
    private readonly Label scanPromptLabel = new();
    private readonly Label customerRawValue = new();
    private readonly Label customerPartValue = new();
    private readonly Label customerBatchValue = new();
    private readonly Label customerQuantityValue = new();
    private readonly Label boundQuantityValue = new();
    private readonly Label remainingQuantityValue = new();
    private string currentOperation = InboundOperation;
    private readonly string bindingTaskId = Guid.NewGuid().ToString("D");
    private bool productMasterResolved;
    private bool partMasterLookupInProgress;
    private int currentGridRowIndex = -1;
    private WxpdaPartMasterItem? currentProductMaster;
    private readonly Dictionary<string, int> scannedChildCounts = new(StringComparer.OrdinalIgnoreCase);

    public MainForm()
    {
        Text = "WXPDA - 仓储作业终端";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 900);
        ClientSize = new Size(1440, 1400);
        BackColor = PageBackground;
        Font = new Font("Microsoft YaHei UI", 10F);
        KeyPreview = true;

        BuildLayout();
        StartClock();
        Shown += (_, _) => barcodeInput.Focus();
    }

    private void BuildLayout()
    {
        Controls.Add(BuildRootLayout());
    }

    private Control BuildRootLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = PageBackground,
            Padding = new Padding(0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildContent(), 0, 1);
        return root;
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(28, 0, 28, 0) };
        var deviceLabel = new Label
        {
            AutoSize = true,
            Text = "WXPDA",
            ForeColor = Color.FromArgb(204, 220, 238),
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
            Anchor = AnchorStyles.Left,
            Location = new Point(28, 30)
        };
        header.Controls.Add(deviceLabel);

        clockLabel.AutoSize = false;
        clockLabel.Width = 280;
        clockLabel.Height = 34;
        clockLabel.ForeColor = Color.FromArgb(220, 231, 244);
        clockLabel.Font = new Font("Microsoft YaHei UI", 10F);
        clockLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        clockLabel.TextAlign = ContentAlignment.MiddleRight;
        clockLabel.Location = new Point(header.ClientSize.Width - clockLabel.Width - 28, 23);
        header.Controls.Add(clockLabel);
        header.Resize += (_, _) => clockLabel.Left = header.ClientSize.Width - clockLabel.Width - 28;
        return header;
    }

    private Control BuildContent()
    {
        var content = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = PageBackground,
            Padding = new Padding(0, 40, 0, 30)
        };

        var body = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 6,
            Width = Math.Min(1200, Math.Max(720, ClientSize.Width - 80)),
            Height = 1433,
            Anchor = AnchorStyles.Top,
            BackColor = PageBackground,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 620));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 330));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        body.Controls.Add(BuildPageTitle(), 0, 0);
        body.Controls.Add(BuildInputPanel(), 0, 1);
        body.Controls.Add(BuildStatusStrip(), 0, 2);
        body.Controls.Add(BuildCustomerInfoPanel(), 0, 3);
        body.Controls.Add(BuildScanResultsPanel(), 0, 4);
        body.Controls.Add(startProcessingButton, 0, 5);
        content.Controls.Add(body);
        content.Resize += (_, _) =>
        {
            body.Width = Math.Min(1200, Math.Max(720, content.ClientSize.Width - 80));
            body.Left = Math.Max(0, (content.ClientSize.Width - body.Width) / 2);
        };
        body.Left = Math.Max(0, (content.ClientSize.Width - body.Width) / 2);
        return content;
    }

    private Control BuildPageTitle()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = HeadingBlue,
            Padding = new Padding(20)
        };
        scanPromptLabel.Dock = DockStyle.Fill;
        scanPromptLabel.Text = "请扫描客户标签";
        scanPromptLabel.ForeColor = Color.White;
        scanPromptLabel.Font = new Font("Microsoft YaHei UI", 32F, FontStyle.Bold);
        scanPromptLabel.TextAlign = ContentAlignment.MiddleCenter;
        panel.Controls.Add(scanPromptLabel);
        return panel;
    }

    private Control BuildNavigation()
    {
        var panel = CreateCardPanel();
        panel.Padding = new Padding(12, 14, 12, 12);

        var title = CreateSectionTitle("作业菜单");
        title.Dock = DockStyle.Top;
        title.Height = 32;
        panel.Controls.Add(title);

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Color.White
        };
        panel.Controls.Add(menu);

        AddMenuButton(menu, InboundOperation, InboundOperation);
        AddMenuButton(menu, "生产报工", "生产报工");
        AddMenuButton(menu, "物料盘点", "物料盘点");
        AddMenuButton(menu, "异常上报", "异常上报");
        AddMenuButton(menu, "系统设置", "系统设置");
        menuButtons[InboundOperation].BackColor = Blue;
        menuButtons[InboundOperation].ForeColor = Color.White;
        return panel;
    }

    private void AddMenuButton(Control parent, string key, string text)
    {
        var button = new Button
        {
            Text = text,
            Width = 164,
            Height = 48,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            BackColor = Color.White,
            ForeColor = Color.FromArgb(55, 65, 81),
            Font = new Font("Microsoft YaHei UI", 11F),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Cursor = Cursors.Hand,
            Tag = key,
            Margin = new Padding(0, 0, 0, 6)
        };
        button.Click += (_, _) => SelectOperation(key);
        parent.Controls.Add(button);
        menuButtons[key] = button;
    }

    private Control BuildInputPanel()
    {
        var outer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = InputGold,
            Padding = new Padding(6),
            Margin = new Padding(0)
        };
        var inner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = HeadingBlue,
            Padding = new Padding(5)
        };
        barcodeInput.Dock = DockStyle.Fill;
        barcodeInput.Multiline = true;
        barcodeInput.AutoSize = false;
        barcodeInput.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
        barcodeInput.PlaceholderText = "请扫描或输入条码";
        barcodeInput.BorderStyle = BorderStyle.None;
        barcodeInput.BackColor = InputYellow;
        barcodeInput.ForeColor = Color.FromArgb(31, 41, 55);
        barcodeInput.Margin = new Padding(0);
        barcodeInput.Padding = new Padding(14, 10, 14, 10);
        barcodeInput.KeyDown += BarcodeInputKeyDown;
        inner.Controls.Add(barcodeInput);
        outer.Controls.Add(inner);
        return outer;
    }

    private Control BuildStatusStrip()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SuccessBackground,
            Padding = new Padding(18, 0, 18, 0),
            Margin = new Padding(0)
        };
        statusLabel.Text = "就绪，请扫描条码";
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        panel.Controls.Add(statusLabel);
        return panel;
    }

    private Control BuildCustomerInfoPanel()
    {
        var panel = CreateCardPanel();
        panel.Padding = new Padding(24, 18, 24, 18);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = CreateLargeSectionTitle("客户标签信息");
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(CreateFieldCaption("客户标签原始内容"), 0, 1);
        ConfigureValueLabel(customerRawValue);
        layout.Controls.Add(customerRawValue, 0, 2);
        layout.Controls.Add(CreateFieldCaption("客户物料号/本厂品号"), 0, 3);
        ConfigureValueLabel(customerPartValue);
        layout.Controls.Add(customerPartValue, 0, 4);
        layout.Controls.Add(CreateFieldCaption("客户批次 / 单位"), 0, 5);
        ConfigureValueLabel(customerBatchValue);
        layout.Controls.Add(customerBatchValue, 0, 6);

        var statistics = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 0)
        };
        for (var i = 0; i < 3; i++)
        {
            statistics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        }
        statistics.Controls.Add(CreateStatisticCard("客户数量", customerQuantityValue), 0, 0);
        statistics.Controls.Add(CreateStatisticCard("已绑定", boundQuantityValue), 1, 0);
        statistics.Controls.Add(CreateStatisticCard("剩余", remainingQuantityValue), 2, 0);
        layout.Controls.Add(statistics, 0, 7);
        panel.Controls.Add(layout);
        ResetCustomerSummary();
        return panel;
    }

    private static Label CreateLargeSectionTitle(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(16, 24, 40),
            Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private static Label CreateFieldCaption(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(16, 24, 40),
            Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
            TextAlign = ContentAlignment.BottomLeft
        };
    }

    private static void ConfigureValueLabel(Label label)
    {
        label.Dock = DockStyle.Fill;
        label.BorderStyle = BorderStyle.FixedSingle;
        label.BackColor = Color.FromArgb(247, 249, 251);
        label.ForeColor = Color.FromArgb(16, 24, 40);
        label.Font = new Font("Microsoft YaHei UI", 12F);
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.Padding = new Padding(14, 0, 14, 0);
        label.AutoEllipsis = true;
    }

    private static Panel CreateStatisticCard(string title, Label valueLabel)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(238, 243, 247),
            Margin = new Padding(0, 0, 8, 0),
            Padding = new Padding(8, 4, 8, 4)
        };
        var caption = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(16, 24, 40),
            Font = new Font("Microsoft YaHei UI", 13F)
        };
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.Text = "0";
        valueLabel.TextAlign = ContentAlignment.MiddleCenter;
        valueLabel.Padding = new Padding(0);
        valueLabel.BorderStyle = BorderStyle.None;
        valueLabel.BackColor = Color.Transparent;
        valueLabel.Font = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold);
        panel.Controls.Add(valueLabel);
        panel.Controls.Add(caption);
        return panel;
    }

    private Control BuildKeypad()
    {
        var keypad = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 4,
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Color.White
        };
        for (var i = 0; i < 3; i++)
        {
            keypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        }
        for (var i = 0; i < 4; i++)
        {
            keypad.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        }

        var keys = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "退格", "0", "清除" };
        foreach (var key in keys)
        {
            var button = new Button
            {
                Text = key,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = Border, BorderSize = 1 },
                BackColor = key is "退格" or "清除" ? Color.FromArgb(247, 249, 252) : PaleBlue,
                ForeColor = key is "退格" or "清除" ? Color.FromArgb(75, 85, 99) : Navy,
                Font = new Font("Segoe UI", key.Length > 1 ? 10F : 14F, FontStyle.Bold),
                Margin = new Padding(3),
                Cursor = Cursors.Hand
            };
            button.Click += (_, _) => KeypadClick(key);
            keypad.Controls.Add(button);
        }
        return keypad;
    }

    private Control BuildHistoryPanel()
    {
        var panel = CreateCardPanel();
        panel.Padding = new Padding(14, 14, 14, 12);

        var title = CreateSectionTitle("本次作业");
        title.Dock = DockStyle.Top;
        title.Height = 32;
        panel.Controls.Add(title);

        operationHistory.Dock = DockStyle.Fill;
        operationHistory.BorderStyle = BorderStyle.None;
        operationHistory.BackColor = Color.White;
        operationHistory.ForeColor = Color.FromArgb(75, 85, 99);
        operationHistory.Font = new Font("Microsoft YaHei UI", 9F);
        operationHistory.HorizontalScrollbar = false;
        operationHistory.IntegralHeight = false;
        operationHistory.Items.Add("暂无扫描记录");
        panel.Controls.Add(operationHistory);

        var count = new Label
        {
            Text = "今日完成：0 件",
            Dock = DockStyle.Bottom,
            Height = 30,
            TextAlign = ContentAlignment.BottomLeft,
            ForeColor = Blue,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };
        panel.Controls.Add(count);
        return panel;
    }

    private Control BuildScanResultsPanel()
    {
        var panel = CreateCardPanel();
        panel.Padding = new Padding(18, 10, 18, 10);

        var title = CreateLargeSectionTitle("零件绑定明细（最新在上）");
        title.Dock = DockStyle.Top;
        title.Height = 60;
        panel.Controls.Add(title);

        scanResultsGrid.Dock = DockStyle.Fill;
        scanResultsGrid.AllowUserToAddRows = false;
        scanResultsGrid.AllowUserToDeleteRows = false;
        scanResultsGrid.AllowUserToResizeRows = false;
        scanResultsGrid.AutoGenerateColumns = false;
        scanResultsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        scanResultsGrid.BackgroundColor = Color.White;
        scanResultsGrid.BorderStyle = BorderStyle.None;
        scanResultsGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(231, 237, 243),
            ForeColor = Navy,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleCenter
        };
        scanResultsGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            ForeColor = Color.FromArgb(31, 41, 55),
            SelectionBackColor = Color.FromArgb(224, 237, 249),
            SelectionForeColor = Navy,
            Alignment = DataGridViewContentAlignment.MiddleCenter
        };
        scanResultsGrid.EnableHeadersVisualStyles = false;
        scanResultsGrid.ReadOnly = true;
        scanResultsGrid.RowHeadersVisible = false;
        scanResultsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        scanResultsGrid.Columns.Add(CreateGridColumn("steelBatchNo", "钢印批次号", 90));
        scanResultsGrid.Columns.Add(CreateGridColumn("productPartNo", "零件号", 110));
        scanResultsGrid.Columns.Add(CreateGridColumn("productBatchNo", "批次号", 90));
        scanResultsGrid.Columns.Add(CreateGridColumn("serialNo", "流水号", 70));
        scanResultsGrid.Columns.Add(CreateGridColumn("traceCode", "精確追溯碼", 170));
        scanResultsGrid.Columns.Add(CreateGridColumn("bushingPartNo", "衬套零件号", 110));
        scanResultsGrid.Columns.Add(CreateGridColumn("bushingSupplierCode", "衬套厂商代码", 100));
        scanResultsGrid.Columns.Add(CreateGridColumn("bushingBatchNo", "衬套批次号", 100));
        startProcessingButton.Text = "開始加工";
        startProcessingButton.Dock = DockStyle.Bottom;
        startProcessingButton.Height = 64;
        startProcessingButton.Enabled = false;
        startProcessingButton.FlatStyle = FlatStyle.Flat;
        startProcessingButton.FlatAppearance.BorderSize = 0;
        startProcessingButton.BackColor = Blue;
        startProcessingButton.ForeColor = Color.White;
        startProcessingButton.Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
        startProcessingButton.Cursor = Cursors.Hand;
        startProcessingButton.Click += async (_, _) => await StartProcessingAsync();
        panel.Controls.Add(startProcessingButton);
        panel.Controls.Add(scanResultsGrid);
        return panel;
    }

    private static DataGridViewTextBoxColumn CreateGridColumn(string name, string headerText, float fillWeight)
    {
        return new DataGridViewTextBoxColumn
        {
            Name = name,
            DataPropertyName = name,
            HeaderText = headerText,
            FillWeight = fillWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
    }

    private Control BuildStatusBar()
    {
        var status = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(232, 237, 245), Padding = new Padding(18, 0, 18, 0) };
        var left = new Label
        {
            Text = "● 在线    设备：WXPDA-01",
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(22, 132, 87),
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold)
        };
        status.Controls.Add(left);

        var right = new Label
        {
            Text = "F1 操作提示    |    Enter 确认    |    Esc 清空",
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(107, 114, 128),
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        status.Controls.Add(right);
        return status;
    }

    private static Panel CreateCardPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(0)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    private static Label CreateSectionTitle(string text)
    {
        return new Label
        {
            Text = text,
            ForeColor = Navy,
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private static Button CreateActionButton(string text, Color backColor)
    {
        return new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            BackColor = backColor,
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
    }

    private void StartClock()
    {
        UpdateClock();
        clockTimer.Interval = 1000;
        clockTimer.Tick += (_, _) => UpdateClock();
        clockTimer.Start();
    }

    private void UpdateClock()
    {
        clockLabel.Text = DateTime.Now.ToString("yyyy-MM-dd  HH:mm:ss");
        if (clockLabel.Parent is Control parent)
        {
            clockLabel.Left = parent.ClientSize.Width - clockLabel.Width - 28;
        }
    }

    private void BarcodeInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            ConfirmInput();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            ClearInput();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F1)
        {
            ShowHelp();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void KeypadClick(string key)
    {
        if (key == "退格")
        {
            if (barcodeInput.SelectionLength > 0)
            {
                barcodeInput.SelectedText = string.Empty;
            }
            else if (barcodeInput.SelectionStart > 0)
            {
                barcodeInput.Text = barcodeInput.Text.Remove(barcodeInput.SelectionStart - 1, 1);
                barcodeInput.SelectionStart = Math.Max(0, barcodeInput.SelectionStart - 1);
            }
        }
        else if (key == "清除")
        {
            ClearInput();
        }
        else
        {
            barcodeInput.SelectedText = key;
            barcodeInput.SelectionStart = barcodeInput.Text.Length;
        }
        barcodeInput.Focus();
    }

    private async void ConfirmInput()
    {
        if (partMasterLookupInProgress)
        {
            return;
        }

        var value = barcodeInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            statusLabel.Text = "请输入或扫描条码后再确认";
            statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
            barcodeInput.Focus();
            return;
        }

        if (operationHistory.Items.Count == 1 && operationHistory.Items[0]?.ToString() == "暂无扫描记录")
        {
            operationHistory.Items.Clear();
        }
        bool isBushingCode = currentOperation == InboundOperation
            && value.StartsWith("10#", StringComparison.Ordinal);
        WxpdaBarcodeResult? decoded = null;
        if (isBushingCode && !WxpdaBarcodeRule.TryDecode(value, out decoded))
        {
            await SaveFailureAsync(
                value,
                "ASSEMBLY",
                "InvalidBarcode",
                "二维码不符合 WXPDA 衬套二维码规则。",
                "Product",
                25,
                WxpdaBarcodeRule.RuleName,
                null,
                null);
            statusLabel.Text = $"条码不符合规则：{WxpdaBarcodeRule.RuleName}";
            statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
            barcodeInput.SelectAll();
            barcodeInput.Focus();
            return;
        }

        if (decoded != null && currentOperation == InboundOperation && !productMasterResolved)
        {
            partMasterLookupInProgress = true;
            try
            {
                statusLabel.Text = $"正在查找产品主数据：{decoded.MaterialNo}";
                statusLabel.ForeColor = Blue;

                WxpdaPartMasterLookupResult lookup =
                    await partMasterService.FindAsync(decoded.MaterialNo);
                if (!lookup.Found)
                {
                    await SaveFailureAsync(
                        value,
                        "ASSEMBLY",
                        "PartMasterNotFound",
                        "本地 JSON 与 PartMaster API 都找不到产品主数据。",
                        "Product",
                        null,
                        null,
                        decoded.MaterialNo,
                        decoded.BatchNo);
                    statusLabel.Text = $"找不到产品主数据：{decoded.MaterialNo}";
                    statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
                    MessageBox.Show(
                        $"本地 JSON 和 PartMaster API 都找不到产品主数据：\n{decoded.MaterialNo}",
                        "产品主数据不存在",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    barcodeInput.SelectAll();
                    barcodeInput.Focus();
                    return;
                }

                productMasterResolved = true;
                currentProductMaster = lookup.Item;
                scannedChildCounts.Clear();
                scanDrafts.Clear();
                startProcessingButton.Enabled = false;
                AddProductRow(decoded, value);
                AddScanDraft(
                    "ASSEMBLY",
                    value,
                    25,
                    WxpdaBarcodeRule.RuleName,
                    "Product");
                statusLabel.Text = $"产品主数据已找到（来源：{lookup.Source}），等待下一次扫描";
                statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
                scanPromptLabel.Text = "请扫描钢印日期";
            }
            catch (Exception ex)
            {
                await SaveFailureAsync(
                    value,
                    "ASSEMBLY",
                    "PartMasterLookupFailed",
                    "查询产品主数据 API 失败：" + ex.Message,
                    "Product",
                    null,
                    null,
                    decoded?.MaterialNo,
                    decoded?.BatchNo);
                statusLabel.Text = "产品主数据查询失败";
                statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
                MessageBox.Show(
                    "查询产品主数据失败：\n" + ex.Message,
                    "产品主数据查询失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }
            finally
            {
                partMasterLookupInProgress = false;
            }
        }

        if (decoded == null
            && currentOperation == InboundOperation
            && productMasterResolved
            && currentGridRowIndex >= 0
            && string.IsNullOrWhiteSpace(GetGridCellValue(currentGridRowIndex, "steelBatchNo")))
        {
            if (!DateTime.TryParseExact(
                    value,
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _))
            {
                await SaveFailureAsync(
                    value,
                    "TIME_BATCH",
                    "InvalidSteelBatchNo",
                    "钢印批次号必须是 yyyyMMdd 八位日期格式。",
                    "SteelBatch",
                    null,
                    "WXPDA钢印批次号",
                    null,
                    value);
                statusLabel.Text = "钢印批次号格式错误，请扫描 8 位日期，例如 20260630";
                statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            scanResultsGrid.Rows[currentGridRowIndex].Cells["steelBatchNo"].Value = value;
            AddScanDraft(
                "TIME_BATCH",
                value,
                null,
                "WXPDA钢印批次号",
                "SteelBatch");
            operationHistory.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  钢印批次号：{value}");
            statusLabel.Text = $"钢印批次号已录入：{value}，等待下一次扫描";
            statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
            scanPromptLabel.Text = "请扫描子件二维码";
            barcodeInput.Clear();
            barcodeInput.Focus();
            return;
        }

        if (decoded != null
            && currentOperation == InboundOperation
            && productMasterResolved
            && currentProductMaster != null)
        {
            if (string.IsNullOrWhiteSpace(GetGridCellValue(currentGridRowIndex, "steelBatchNo")))
            {
                await SaveFailureAsync(
                    value,
                    "PART",
                    "InvalidScanOrder",
                    "请先扫描钢印批次号，再扫描子件二维码。",
                    "ChildPart",
                    null,
                    "WXPDA子件二维码",
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = "请先扫描钢印批次号，再扫描子件二维码";
                statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
                MessageBox.Show(
                    "请先扫描钢印批次号，再扫描子件二维码。",
                    "扫描顺序错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            WxpdaPartMasterItem? child = FindChildPart(currentProductMaster, decoded.MaterialNo);
            if (child == null)
            {
                await SaveFailureAsync(
                    value,
                    "PART",
                    "ChildPartNotFound",
                    "扫描的子件零件号不在当前产品主数据的子件清单中。",
                    "ChildPart",
                    null,
                    "WXPDA子件二维码",
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = $"子件不符合当前产品：{decoded.MaterialNo}";
                statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
                MessageBox.Show(
                    $"子件零件号不在当前产品的子件清单中：\n{decoded.MaterialNo}",
                    "子件不匹配",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            string childKey = GetPartMasterKey(child, decoded.MaterialNo);
            int requiredQuantity = Math.Max(1, child.ComponentQuantity ?? 1);
            int scannedQuantity = scannedChildCounts.TryGetValue(childKey, out int currentCount)
                ? currentCount
                : 0;
            if (scannedQuantity >= requiredQuantity)
            {
                await SaveFailureAsync(
                    value,
                    "PART",
                    "ChildQuantityExceeded",
                    $"子件已达到配方数量：{scannedQuantity}/{requiredQuantity}，不允许继续扫描。",
                    "ChildPart",
                    null,
                    "WXPDA子件二维码",
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = $"子件数量已完成：{scannedQuantity}/{requiredQuantity}";
                statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
                MessageBox.Show(
                    $"子件 {decoded.MaterialNo} 已达到配方数量 {requiredQuantity}，不能重复扫描。",
                    "子件数量已完成",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            scannedChildCounts[childKey] = scannedQuantity + 1;
            FillBushingRow(child, decoded);
            AddScanDraft(
                "PART",
                value,
                null,
                "WXPDA子件二维码",
                "ChildPart");
            operationHistory.Items.Insert(
                0,
                $"{DateTime.Now:HH:mm:ss}  [WXPDA子件二维码] {decoded.MaterialNo} / {decoded.SupplierCode} / {decoded.BatchNo}");
            statusLabel.Text = requiredQuantity > 1
                ? $"子件已匹配并填入：{decoded.MaterialNo}（{scannedQuantity + 1}/{requiredQuantity}），等待下一次扫描"
                : $"子件已匹配并填入：{decoded.MaterialNo}，等待下一次扫描";
            UpdateStartProcessingState();
            statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
            scanPromptLabel.Text = startProcessingButton.Enabled
                ? "配方已完成，请开始加工"
                : "请继续扫描子件二维码";
            barcodeInput.Clear();
            barcodeInput.Focus();
            return;
        }

        if (decoded != null)
        {
            string traceText = string.IsNullOrWhiteSpace(decoded.QrCode)
                ? string.Empty
                : $"，追溯码：{decoded.QrCode}";
            operationHistory.Items.Insert(
                0,
                $"{DateTime.Now:HH:mm:ss}  [{decoded.RuleName}] {decoded.MaterialNo} / {decoded.SupplierCode} / {decoded.BatchNo}{traceText}");
            statusLabel.Text = $"已按规则“{decoded.RuleName}”解码，等待下一次扫描";
        }
        else
        {
            operationHistory.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  {value}");
            statusLabel.Text = $"已接收：{value}，等待下一次扫描";
        }
        statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
        barcodeInput.Clear();
        barcodeInput.Focus();
    }

    private void ClearInput()
    {
        barcodeInput.Clear();
        productMasterResolved = false;
        currentGridRowIndex = -1;
        currentProductMaster = null;
        scannedChildCounts.Clear();
        scanDrafts.Clear();
        startProcessingButton.Enabled = false;
        ResetCustomerSummary();
        scanPromptLabel.Text = "请扫描客户标签";
        statusLabel.Text = "就绪，请扫描条码";
        statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
        barcodeInput.Focus();
    }

    private void SelectOperation(string operation)
    {
        currentOperation = operation;
        productMasterResolved = false;
        currentGridRowIndex = -1;
        currentProductMaster = null;
        scannedChildCounts.Clear();
        scanDrafts.Clear();
        startProcessingButton.Enabled = false;
        ResetCustomerSummary();
        scanPromptLabel.Text = operation == InboundOperation
            ? "请扫描客户标签"
            : $"请扫描{operation}";
        foreach (var button in menuButtons.Values)
        {
            button.BackColor = Color.White;
            button.ForeColor = Color.FromArgb(55, 65, 81);
        }
        menuButtons[operation].BackColor = Blue;
        menuButtons[operation].ForeColor = Color.White;
        statusLabel.Text = operation == InboundOperation
            ? $"已切换至“{operation}”，当前规则：{WxpdaBarcodeRule.RuleName}"
            : $"已切换至“{operation}”，请扫描条码";
        statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
        barcodeInput.Focus();
    }

    private void ShowHelp()
    {
        MessageBox.Show(
            "操作方式：\n\n1. 使用扫码枪扫描，或在输入框键入编号。\n2. 扫码枪回车后自动确认。\n3. 也可以使用右侧数字键盘输入。\n4. Esc 清空当前输入，F1 查看本提示。",
            "WXPDA 操作提示",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        barcodeInput.Focus();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        clockTimer.Stop();
        clockTimer.Dispose();
        base.OnFormClosed(e);
    }

    private void AddProductRow(WxpdaBarcodeResult decoded, string rawValue)
    {
        currentGridRowIndex = scanResultsGrid.Rows.Add();
        scanResultsGrid.Rows[currentGridRowIndex].Cells["productPartNo"].Value = decoded.MaterialNo;
        scanResultsGrid.Rows[currentGridRowIndex].Cells["productBatchNo"].Value =
            decoded.BatchNo.Length >= 8 ? decoded.BatchNo[..8] : decoded.BatchNo;
        scanResultsGrid.Rows[currentGridRowIndex].Cells["serialNo"].Value =
            decoded.BatchNo.Length > 8 ? decoded.BatchNo[8..] : string.Empty;
        scanResultsGrid.Rows[currentGridRowIndex].Cells["traceCode"].Value = decoded.QrCode ?? string.Empty;
        scanResultsGrid.CurrentCell = scanResultsGrid.Rows[currentGridRowIndex].Cells["productPartNo"];
        customerRawValue.Text = rawValue;
        customerPartValue.Text = decoded.MaterialNo;
        customerBatchValue.Text = decoded.BatchNo.Length >= 8
            ? $"{decoded.BatchNo[..8]} / {(decoded.BatchNo.Length > 8 ? decoded.BatchNo[8..] : "/")}"
            : decoded.BatchNo;
        UpdateCustomerSummary();
    }

    private void ResetCustomerSummary()
    {
        customerRawValue.Text = string.Empty;
        customerPartValue.Text = "/";
        customerBatchValue.Text = "/";
        customerQuantityValue.Text = "0";
        boundQuantityValue.Text = "0";
        remainingQuantityValue.Text = "0";
    }

    private void UpdateCustomerSummary()
    {
        if (currentProductMaster == null)
        {
            customerQuantityValue.Text = "0";
            boundQuantityValue.Text = "0";
            remainingQuantityValue.Text = "0";
            return;
        }

        int totalQuantity = GetRecipeItems(currentProductMaster)
            .Sum(item => Math.Max(1, item.ComponentQuantity ?? 1));
        int boundQuantity = scannedChildCounts.Values.Sum();
        customerQuantityValue.Text = totalQuantity.ToString(CultureInfo.InvariantCulture);
        boundQuantityValue.Text = boundQuantity.ToString(CultureInfo.InvariantCulture);
        remainingQuantityValue.Text = Math.Max(0, totalQuantity - boundQuantity)
            .ToString(CultureInfo.InvariantCulture);
    }

    private string GetGridCellValue(int rowIndex, string columnName)
    {
        if (rowIndex < 0 || rowIndex >= scanResultsGrid.Rows.Count)
        {
            return string.Empty;
        }

        return Convert.ToString(scanResultsGrid.Rows[rowIndex].Cells[columnName].Value) ?? string.Empty;
    }

    private void FillBushingRow(WxpdaPartMasterItem child, WxpdaBarcodeResult decoded)
    {
        if (!string.IsNullOrWhiteSpace(GetGridCellValue(currentGridRowIndex, "bushingPartNo")))
        {
            int previousRowIndex = currentGridRowIndex;
            currentGridRowIndex = scanResultsGrid.Rows.Add();
            foreach (string columnName in new[]
                     {
                         "steelBatchNo",
                         "productPartNo",
                         "productBatchNo",
                         "serialNo",
                         "traceCode"
                     })
            {
                scanResultsGrid.Rows[currentGridRowIndex].Cells[columnName].Value =
                    scanResultsGrid.Rows[previousRowIndex].Cells[columnName].Value;
            }
        }

        string bushingPartNo = !string.IsNullOrWhiteSpace(child.ErpPartNo)
            ? child.ErpPartNo
            : child.JhsPartNo ?? child.CustomerMaterialNo ?? decoded.MaterialNo;

        scanResultsGrid.Rows[currentGridRowIndex].Cells["bushingPartNo"].Value = bushingPartNo;
        scanResultsGrid.Rows[currentGridRowIndex].Cells["bushingSupplierCode"].Value = decoded.SupplierCode;
        scanResultsGrid.Rows[currentGridRowIndex].Cells["bushingBatchNo"].Value = decoded.BatchNo;
        scanResultsGrid.CurrentCell = scanResultsGrid.Rows[currentGridRowIndex].Cells["bushingPartNo"];
    }

    private static WxpdaPartMasterItem? FindChildPart(
        WxpdaPartMasterItem parent,
        string partNo)
    {
        foreach (WxpdaPartMasterItem child in parent.Children ?? new List<WxpdaPartMasterItem>())
        {
            if (string.Equals(child.JhsPartNo, partNo, StringComparison.OrdinalIgnoreCase)
                || string.Equals(child.CustomerMaterialNo, partNo, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }

            WxpdaPartMasterItem? nested = FindChildPart(child, partNo);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private static string GetPartMasterKey(WxpdaPartMasterItem item, string fallbackPartNo)
    {
        return item.JhsPartNo
            ?? item.CustomerMaterialNo
            ?? item.ErpPartNo
            ?? fallbackPartNo;
    }

    private void AddScanDraft(
        string stepCode,
        string scanContent,
        int? ruleId,
        string ruleName,
        string barcodeType)
    {
        scanDrafts.Add(new WxpdaScanDraft
        {
            StepCode = stepCode,
            ScanContent = scanContent,
            RuleId = ruleId,
            RuleName = ruleName,
            BarcodeType = barcodeType,
            ScanTime = DateTime.Now
        });
    }

    private void UpdateStartProcessingState()
    {
        UpdateCustomerSummary();
        startProcessingButton.Enabled = IsRecipeComplete();
        if (startProcessingButton.Enabled)
        {
            statusLabel.Text = "配方数量已完成，可以开始加工";
            statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
            scanPromptLabel.Text = "配方已完成，请开始加工";
        }
    }

    private bool IsRecipeComplete()
    {
        if (!productMasterResolved
            || currentProductMaster == null
            || currentGridRowIndex < 0
            || string.IsNullOrWhiteSpace(GetGridCellValue(currentGridRowIndex, "steelBatchNo")))
        {
            return false;
        }

        List<WxpdaPartMasterItem> recipeItems = GetRecipeItems(currentProductMaster).ToList();
        if (recipeItems.Count == 0)
        {
            return false;
        }

        return recipeItems.All(item =>
        {
            string key = GetPartMasterKey(item, item.JhsPartNo ?? string.Empty);
            int required = Math.Max(1, item.ComponentQuantity ?? 1);
            return scannedChildCounts.TryGetValue(key, out int scanned) && scanned >= required;
        });
    }

    private static IEnumerable<WxpdaPartMasterItem> GetRecipeItems(WxpdaPartMasterItem parent)
    {
        foreach (WxpdaPartMasterItem child in parent.Children ?? new List<WxpdaPartMasterItem>())
        {
            yield return child;
            foreach (WxpdaPartMasterItem nested in GetRecipeItems(child))
            {
                yield return nested;
            }
        }
    }

    private async Task StartProcessingAsync()
    {
        if (!IsRecipeComplete())
        {
            startProcessingButton.Enabled = false;
            return;
        }

        startProcessingButton.Enabled = false;
        statusLabel.Text = "正在保存扫描记录并开始加工……";
        statusLabel.ForeColor = Blue;

        try
        {
            await scanService.SaveScansAsync(bindingTaskId, scanDrafts);
            statusLabel.Text = "扫描记录保存成功，已开始加工";
            statusLabel.ForeColor = Color.FromArgb(22, 132, 87);
            operationHistory.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  开始加工成功");
            MessageBox.Show(
                "扫描记录保存成功，已开始加工。",
                "开始加工",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            startProcessingButton.Enabled = true;
            statusLabel.Text = "开始加工失败";
            statusLabel.ForeColor = Color.FromArgb(208, 74, 74);
            await SaveFailureAsync(
                string.Join("\n", scanDrafts.Select(item => item.ScanContent)),
                "START_PROCESSING",
                "StartProcessingSaveFailed",
                "开始加工保存扫描记录失败：" + ex.Message,
                "WXPDA",
                null,
                "WXPDA_BUSHING",
                null,
                null);
            MessageBox.Show(
                "开始加工失败：\n" + ex.Message,
                "开始加工失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async Task SaveFailureAsync(
        string rawCode,
        string scanStage,
        string failureType,
        string failureReason,
        string? parsedBarcodeType,
        int? ruleId,
        string? ruleName,
        string? parsedPartNo,
        string? parsedBatchNo)
    {
        try
        {
            await failureService.SaveAsync(new WxpdaFailureRequest
            {
                BindingTaskId = bindingTaskId,
                ScanRawCode = rawCode,
                ScanStage = scanStage,
                FailureType = failureType,
                FailureReason = failureReason,
                ParsedBarcodeType = parsedBarcodeType,
                RuleId = ruleId,
                RuleName = ruleName,
                ParsedPartNo = parsedPartNo,
                ParsedBatchNo = parsedBatchNo,
                ScanTime = DateTime.Now.ToString("O")
            });
        }
        catch (Exception ex)
        {
            operationHistory.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  失败记录保存失败：{ex.Message}");
        }
    }
}
