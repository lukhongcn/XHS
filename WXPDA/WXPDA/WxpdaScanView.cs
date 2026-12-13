using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
using System.Net.NetworkInformation;
using WXPDA.Ui;

namespace WXPDA;

public sealed partial class MainForm
{
    private const int DwmWindowCornerPreference = 33;
    private const int DwmRound = 2;
    private const int DwmDoNotRound = 1;

    private void ConfigureStartupWindow()
    {
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int percent = uiLayout.WindowSizePercent;
        int width = Math.Min(area.Width - Px(16), Math.Max(Px(860), area.Width * percent / 100));
        int height = Math.Min(area.Height - Px(16), Math.Max(Px(430), area.Height * percent / 100));
        StartPosition = FormStartPosition.Manual;
        WindowState = FormWindowState.Normal;
        MinimumSize = new Size(Math.Min(Px(860), width), Math.Min(Px(430), height));
        Bounds = new Rectangle(area.Left + (area.Width - width) / 2,
            area.Top + (area.Height - height) / 2, width, height);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            int corners = uiLayout.RoundedWindow ? DwmRound : DwmDoNotRound;
            DwmSetWindowAttribute(Handle, DwmWindowCornerPreference, ref corners, sizeof(int));
            int caption = ColorTranslator.ToWin32(uiTheme.HeaderBackground);
            int text = ColorTranslator.ToWin32(uiTheme.OnPrimary);
            DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
            DwmSetWindowAttribute(Handle, 36, ref text, sizeof(int));
        }
    }

    private readonly ToolTip hints = new();
    private readonly HmiButton cancelScanButton = new() { Icon = HmiIcon.Error };
    private readonly Dictionary<(float, FontStyle), Font> fonts = new();
    private readonly Panel steps = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly Label network = new();
    private readonly Label mes = new();
    private readonly Label device = new();
    private bool compact;
    // 仅在原有保存成功分支更新，供步骤条使用。
    private bool saved;
    private int Px(float logical) => (int)Math.Round(logical * DeviceDpi / 96f);
    private Color Paper => uiTheme.CardBackground;

    private Font Face(float size, FontStyle style = FontStyle.Bold)
    {
        if (!fonts.TryGetValue((size, style), out var font))
            fonts[(size, style)] = font = new Font(uiTheme.FontFamily, size, style);
        return font;
    }

    private static TableLayoutPanel Table(Color color, float[] columns, params float[] rows)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackColor = color,
            ColumnCount = columns.Length,
            RowCount = rows.Length
        };
        // 正数是百分比，负数是已换算 DPI 的像素。
        foreach (float c in columns)
            table.ColumnStyles.Add(new ColumnStyle(c < 0 ? SizeType.Absolute : SizeType.Percent, Math.Abs(c)));
        foreach (float r in rows)
            table.RowStyles.Add(new RowStyle(r < 0 ? SizeType.Absolute : SizeType.Percent, Math.Abs(r)));
        return table;
    }

    private HmiPanel Card(Color surface, Color background, Color edge, int pad = 1) =>
        new(background, surface, edge, Px(uiLayout.CornerRadius)) { Padding = new Padding(Px(pad)) };

    private Label Caption(string text, float size, Color color, Label? label = null,
        ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        label ??= new Label();
        label.Dock = DockStyle.Fill;
        label.UseMnemonic = false;
        label.Margin = Padding.Empty;
        label.Text = text;
        label.TextAlign = align;
        label.ForeColor = color;
        label.Font = Face(size);
        label.AutoEllipsis = true;
        return label;
    }

    private Panel Symbol(HmiIcon icon, Color color, int size)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        panel.Resize += (_, _) => panel.Invalidate();
        panel.Paint += (_, e) =>
        {
            int d = Math.Min(Px(size), Math.Min(panel.Width, panel.Height));
            if (icon == HmiIcon.Scan) d = Math.Min(d, panel.Width * 3 / 4);
            HmiArt.Draw(e.Graphics, icon, new Rectangle((panel.Width - d) / 2, (panel.Height - d) / 2, d, d), color);
        };
        return panel;
    }

    private void BuildLayout()
    {
        var root = Table(PageBackground, [100], -Px(uiLayout.HeaderHeight), 100, -Px(uiLayout.FooterHeight));
        var body = Table(PageBackground, [100], -1, -1, 100);
        var top = Table(PageBackground, [100, -1], 100);
        var left = Table(PageBackground, [100], -1, 100);
        var summary = BuildSummary();
        var customer = BuildCustomer(out var partCaption);
        var grid = BuildDetails(out var details, out var toolbar);
        var scan = BuildScan(out var scanTable);
        steps.Paint += PaintSteps;
        steps.Resize += (_, _) => steps.Invalidate();
        left.Controls.Add(steps, 0, 0);
        left.Controls.Add(scan, 0, 1);
        top.Controls.Add(left, 0, 0);
        top.Controls.Add(customer, 1, 0);
        body.Controls.Add(top, 0, 0);
        body.Controls.Add(summary, 0, 1);
        body.Controls.Add(grid, 0, 2);
        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(body, 0, 1);
        root.Controls.Add(BuildFooter(), 0, 2);

        void ResizePage()
        {
            if (ClientSize.Width < 1 || ClientSize.Height < 1) return;
            compact = ClientSize.Width < Px(uiLayout.CompactWidth) || ClientSize.Height < Px(630);
            bool shortWindow = ClientSize.Height < Px(535);
            int gap = Px(compact ? Math.Min(8, uiLayout.SectionGap) : uiLayout.SectionGap);
            int pad = Px(compact ? Math.Min(10, uiLayout.ContentPadding) : uiLayout.ContentPadding);
            int stepHeight = Px(compact ? 42 : uiLayout.StepsHeight);
            int topHeight = stepHeight + Px(compact ? 98 : uiLayout.ScanPanelHeight);
            root.SuspendLayout();
            body.SuspendLayout();
            body.Padding = new Padding(pad, gap, pad, 0);
            root.RowStyles[0].Height = Px(compact ? 40 : uiLayout.HeaderHeight);
            root.RowStyles[2].Height = Px(compact ? 32 : uiLayout.FooterHeight);
            body.RowStyles[0].Height = topHeight + gap;
            body.RowStyles[1].Height = Px(compact ? 62 : uiLayout.StatusPanelHeight) + gap;
            left.RowStyles[0].Height = stepHeight;
            top.Margin = summary.Margin = new Padding(0, 0, 0, gap);
            left.Margin = new Padding(0, 0, gap, 0);
            int width = ClientSize.Width - 2 * pad;
            int desired = Math.Max(width * uiLayout.CustomerPercent / 100, Px(uiLayout.RightPanelMinimumWidth));
            top.ColumnStyles[1].Width = Math.Min(width * 0.36f, desired);
            partCaption.Text = top.ColumnStyles[1].Width < Px(322) ? "衬套物料号\n本厂品号" : "衬套物料号／本厂品号";
            details.RowStyles[0].Height = Px(compact ? 40 : uiLayout.GridToolbarHeight);
            toolbar.ColumnStyles[2].Width = Px(compact ? 84 : 110);
            toolbar.ColumnStyles[3].Width = Px(compact ? 108 : 136);
            scanTable.ColumnStyles[0].Width = Px(compact ? 62 : 106);
            scanTable.ColumnStyles[2].Width = Px(compact ? 130 : 178);
            scanTable.ColumnStyles[3].Width = Px(compact ? 88 : 120);
            scanPromptLabel.Font = Face(compact ? uiTheme.SectionFontSize : uiTheme.TitleFontSize + 2);
            barcodeInput.Font = Face(compact ? uiTheme.ScanInputFontSize - 3 : uiTheme.ScanInputFontSize);
            startProcessingButton.Font = Face(compact ? uiTheme.SectionFontSize : uiTheme.TitleFontSize);
            cancelScanButton.Font = startProcessingButton.Font;
            mes.Visible = ClientSize.Width >= Px(1000);
            network.Visible = ClientSize.Width >= Px(1180);
            scanResultsGrid.DefaultCellStyle.Font = Face(compact ? Math.Max(8, uiTheme.GridFontSize - 2) : uiTheme.GridFontSize, FontStyle.Regular);
            scanResultsGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(Px(2), Px(shortWindow ? 3 : 8), Px(2), Px(shortWindow ? 3 : 8));
            scanResultsGrid.ColumnHeadersDefaultCellStyle.Font = Face(compact ? uiTheme.BodyFontSize - 1 : uiTheme.GridFontSize);
            body.ResumeLayout(true);
            root.ResumeLayout(true);
            steps.Invalidate();
        }
        Controls.Add(root);
        ClientSizeChanged += (_, _) => ResizePage();
        ResizePage();
        ResetCustomerSummary();
        barcodeInput.KeyDown += BarcodeInputKeyDown;
        cancelScanButton.Click += (_, _) => ClearInput();
        startProcessingButton.Click += async (_, _) =>
        {
            cancelScanButton.Enabled = false;
            try
            {
                await StartProcessingAsync();
            }
            finally
            {
                cancelScanButton.Enabled = !partMasterLookupInProgress;
            }
        };
        scanPromptLabel.TextChanged += (_, _) => steps.Invalidate();
        statusLabel.TextChanged += (_, _) => steps.Invalidate();
        startProcessingButton.EnabledChanged += (_, _) => steps.Invalidate();
    }

    private Control BuildHeader()
    {
        var bar = Table(uiTheme.HeaderBackground, [-Px(40), -Px(252), -Px(184), 100], 100);
        bar.Padding = new Padding(Px(12), 0, Px(12), 0);
        bar.Controls.Add(Symbol(HmiIcon.Cube, uiTheme.Accent, 27), 0, 0);
        bar.Controls.Add(Caption(Text, uiTheme.TitleFontSize - 1, uiTheme.OnPrimary), 1, 0);
        Color tint = ControlPaint.Light(uiTheme.HeaderBackground, 0.11f);
        var mode = Card(tint, bar.BackColor, tint, 2);
        mode.Margin = new Padding(0, Px(6), 0, Px(6));
        mode.Controls.Add(Caption($"作业模式   {currentOperation}", uiTheme.BodyFontSize + 1, uiTheme.OnPrimary,
            headerOperationLabel, ContentAlignment.MiddleCenter));
        bar.Controls.Add(mode, 2, 0);
        var info = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        void Item(Label label, string text, Color color)
        {
            Caption(text, uiTheme.BodyFontSize, color, label, ContentAlignment.MiddleCenter);
            label.AutoSize = true;
            label.Dock = DockStyle.None;
            label.Margin = new Padding(Px(9), 0, Px(9), 0);
            info.Controls.Add(label);
        }
        Item(clockLabel, "", uiTheme.OnPrimary);
        Item(device, $"设备  {Environment.MachineName}", uiTheme.OnPrimary);
        Item(mes, "PLC  未检测", uiTheme.OnPrimary);
        Item(network, "", uiTheme.OnPrimary);
        info.Resize += (_, _) => info.Padding = new Padding(0, Math.Max(0, (info.Height - clockLabel.Font.Height) / 2), 0, 0);
        bar.Controls.Add(info, 3, 0);
        UpdateNetwork();
        NetworkChange.NetworkAvailabilityChanged += NetworkChanged;
        return bar;
    }

    private void NetworkChanged(object? sender, NetworkAvailabilityEventArgs e)
    {
        if (IsHandleCreated && !Disposing && !IsDisposed) BeginInvoke(UpdateNetwork);
    }

    private void UpdateNetwork()
    {
        bool available = NetworkInterface.GetIsNetworkAvailable();
        network.Text = available ? "● 本机网络可用" : "● 本机网络中断";
        network.ForeColor = available ? ControlPaint.LightLight(uiTheme.Success) : uiTheme.Warning;
        topOperationLabel.Text = network.Text;
        topOperationLabel.ForeColor = available ? Navy : uiTheme.Error;
    }

    private void PaintSteps(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool stamped = productMasterResolved && !string.IsNullOrWhiteSpace(GetGridCellValue(currentGridRowIndex, "steelBatchNo"));
        bool partCodeSelected = chassisPartCodeConfirmed;
        int active = saved
            ? 5
            : IsRecipeComplete()
                ? 4
                : partCodeSelected
                    ? 3
                    : stamped
                        ? 2
                        : productMasterResolved
                            ? 1
                            : 0;
        string[] titles = { "扫描车架二维码", "扫描车架钢印", "扫描车架零件号", "连续扫描衬套二维码", "完成作业" };
        int unit = steps.Width / titles.Length;
        int cy = steps.Height / 2;
        int d = Math.Min(steps.Height * 2 / 3, Px(compact ? 26 : 38));
        var font = Face(compact ? uiTheme.BodyFontSize - 1 : uiTheme.SectionFontSize + 1);
        for (int i = 0; i < titles.Length; i++)
        {
            int w = TextRenderer.MeasureText(titles[i], font).Width;
            int x = i * unit + Math.Max(0, (unit - d - Px(8) - w) / 2);
            using var brush = new SolidBrush(i < active ? uiTheme.Success : i == active ? Blue : Color.FromArgb(Border.R * 9 / 10, Border.G * 9 / 10, Border.B * 9 / 10));
            var circle = new Rectangle(x, cy - d / 2, d, d);
            g.FillEllipse(brush, circle);
            TextRenderer.DrawText(g, i < active ? "✓" : (i + 1).ToString(), font, circle, uiTheme.OnPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, titles[i], font, new Point(x + d + Px(7), cy - font.Height / 2), Navy);
            if (i == titles.Length - 1 || unit < d + Px(compact ? 122 : 156)) continue;
            int end = (i + 1) * unit + d / 3;
            using var arrow = new Pen(ControlPaint.Dark(Border, 0.1f), Px(2));
            g.DrawLine(arrow, end - d * 2 / 3, cy, end, cy);
            g.DrawLines(arrow, new Point[] { new(end - d / 5, cy - d / 5), new(end, cy), new(end - d / 5, cy + d / 5) });
        }
    }

    private Control BuildScan(out TableLayoutPanel table)
    {
        var card = Card(PaleBlue, PageBackground, Border, 3);
        card.Padding = new Padding(Px(4), Px(5), Px(14), Px(12));
        table = Table(PaleBlue, [-1, 100, -1, -1], 44, 56);
        var symbol = Symbol(HmiIcon.Scan, Blue, 56);
        table.Controls.Add(symbol, 0, 0);
        table.SetRowSpan(symbol, 2);
        table.Controls.Add(Caption("请扫描或输入条码", uiTheme.TitleFontSize, Navy, scanPromptLabel), 1, 0);
        table.SetColumnSpan(scanPromptLabel, 3);
        var input = Card(InputYellow, PaleBlue, Blue, 4);
        input.Padding = new Padding(Px(12), Px(2), Px(12), Px(2));
        var center = Table(InputYellow, [100], 100);
        barcodeInput.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        barcodeInput.Margin = Padding.Empty;
        barcodeInput.BorderStyle = BorderStyle.None;
        barcodeInput.ForeColor = Navy;
        barcodeInput.BackColor = InputYellow;
        barcodeInput.AccessibleName = "扫码输入";
        barcodeInput.GotFocus += (_, _) => { input.Edge = Blue; input.Invalidate(); };
        barcodeInput.LostFocus += (_, _) => { input.Edge = Border; input.Invalidate(); };
        center.Controls.Add(barcodeInput);
        input.Controls.Add(center);
        table.Controls.Add(input, 1, 1);
        startProcessingButton.Text = "开始加工";
        startProcessingButton.Enabled = false;
        startProcessingButton.BackColor = PaleBlue;
        startProcessingButton.Surface = startProcessingButton.Edge = Blue;
        startProcessingButton.Radius = Px(uiLayout.CornerRadius);
        startProcessingButton.ForeColor = uiTheme.OnPrimary;
        startProcessingButton.Margin = new Padding(Px(14), 0, 0, 0);
        table.Controls.Add(startProcessingButton, 2, 1);
        cancelScanButton.Text = "取消";
        cancelScanButton.BackColor = PaleBlue;
        cancelScanButton.Surface = Paper;
        cancelScanButton.ForeColor = Blue;
        cancelScanButton.Edge = Blue;
        cancelScanButton.Radius = startProcessingButton.Radius;
        cancelScanButton.Margin = new Padding(Px(10), 0, 0, 0);
        hints.SetToolTip(cancelScanButton, "取消当前未提交的扫码作业，保留已显示的明细（Esc）");
        table.Controls.Add(cancelScanButton, 3, 1);
        card.Controls.Add(table);
        return card;
    }

    private Control BuildCustomer(out Label partCaption)
    {
        var card = Card(Paper, PageBackground, Border, 6);
        card.Padding = new Padding(Px(12), Px(4), Px(12), Px(6));
        var rows = Table(Paper, [46, 54], 22, 31, 28, 19);
        var title = Table(Paper, [-Px(36), 100], 100);
        title.Margin = new Padding(0, 0, 0, Px(1));
        title.Controls.Add(Symbol(HmiIcon.Tag, Blue, 26), 0, 0);
        title.Controls.Add(Caption(" 衬套信息", uiTheme.SectionFontSize + 1, Navy), 1, 0);
        rows.Controls.Add(title, 0, 0);
        rows.SetColumnSpan(title, 2);
        rows.CellPaint += (_, e) =>
        {
            if (e.Row == 0) return;
            using var pen = new Pen(Border);
            e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Top, e.CellBounds.Right, e.CellBounds.Top);
        };
        Label Field(int index, string name, Label value)
        {
            var caption = Caption(name, uiTheme.BodyFontSize, Navy);
            caption.Margin = new Padding(0, Px(1), 0, 0);
            caption.Font = Face(Math.Max(8, uiTheme.BodyFontSize - 1));
            caption.AutoEllipsis = false;
            rows.Controls.Add(caption, 0, index);
            Caption("", uiTheme.BodyFontSize, Navy, value);
            value.Margin = new Padding(0, Px(2), 0, 0);
            value.Font = Face(Math.Max(8, uiTheme.BodyFontSize - 1), FontStyle.Regular);
            value.TextChanged += (_, _) => hints.SetToolTip(value, value.Text);
            value.DoubleClick += (_, _) =>
            {
                MessageBox.Show(this, value.Text, name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                barcodeInput.Focus();
            };
            rows.Controls.Add(value, 1, index);
            return caption;
        }
        Field(1, "衬套标签原始内码", customerRawValue);
        partCaption = Field(2, "衬套物料号／本厂品号", customerPartValue);
        Field(3, "衬套批次／单位", customerBatchValue);
        card.Controls.Add(rows);
        return card;
    }

    private Control BuildSummary()
    {
        var card = Card(Paper, PageBackground, Border, 6);
        float share = (100f - uiLayout.StatusPercent) / 3;
        var row = Table(Paper, [share, share, share, uiLayout.StatusPercent], 100);
        void Metric(int index, string title, HmiIcon icon, Label value)
        {
            var metric = Table(Paper, [44, 56], 45, 55);
            metric.Padding = new Padding(0, 0, Px(2), 0);
            var image = Symbol(icon, Blue, 38);
            metric.Controls.Add(image, 0, 0);
            metric.SetRowSpan(image, 2);
            metric.Controls.Add(Caption(title, uiTheme.BodyFontSize + 1, Navy), 1, 0);
            metric.Controls.Add(Caption("0", uiTheme.ValueFontSize, Navy, value), 1, 1);
            metric.Resize += (_, _) => value.Font = Face(metric.Height < Px(60) ? 14 : uiTheme.ValueFontSize);
            metric.Paint += (_, e) =>
            {
                using var pen = new Pen(Border);
                e.Graphics.DrawLine(pen, metric.Width - 1, 0, metric.Width - 1, metric.Height);
            };
            row.Controls.Add(metric, index, 0);
        }
        Metric(0, "衬套数量", HmiIcon.Boxes, customerQuantityValue);
        Metric(1, "已绑定", HmiIcon.Cube, boundQuantityValue);
        Metric(2, "剩余数量", HmiIcon.Bookmark, remainingQuantityValue);
        var feedback = Card(Paper, Paper, Border, 4);
        feedback.Margin = new Padding(Px(8), 0, 0, 0);
        Caption("就绪，请扫描车架二维码", uiTheme.TitleFontSize, uiTheme.Success, statusLabel, ContentAlignment.MiddleCenter);
        feedback.Controls.Add(statusLabel);
        void Style()
        {
            Color c = statusLabel.ForeColor;
            int Tint(int channel) => (channel + 6 * 255) / 7;
            feedback.Surface = feedback.Edge = statusLabel.BackColor = Color.FromArgb(Tint(c.R), Tint(c.G), Tint(c.B));
            statusLabel.Icon = c == uiTheme.Success ? HmiIcon.Check : c == uiTheme.Error ? HmiIcon.Error : HmiIcon.Info;
            feedback.Invalidate();
            hints.SetToolTip(statusLabel, statusLabel.Text);
            var font = Face(uiTheme.TitleFontSize + 2);
            int available = feedback.Width - Px(18);
            if (TextRenderer.MeasureText(statusLabel.Text, font).Width > available || feedback.Height < Px(56))
                font = Face(feedback.Height < Px(56) ? uiTheme.BodyFontSize : uiTheme.SectionFontSize);
            statusLabel.Font = font;
        }
        statusLabel.TextChanged += (_, _) => Style();
        statusLabel.ForeColorChanged += (_, _) => Style();
        feedback.Resize += (_, _) => Style();
        Style();
        row.Controls.Add(feedback, 3, 0);
        card.Controls.Add(row);
        return card;
    }

    private Control BuildDetails(out TableLayoutPanel details, out TableLayoutPanel toolbar)
    {
        var card = Card(Paper, PageBackground, Border, 10);
        card.Padding = new Padding(Px(10), Px(2), Px(10), Px(10));
        details = Table(Paper, [100], -1, 100);
        toolbar = Table(Paper, [-Px(42), 100, -1, -1], 100);
        toolbar.Controls.Add(Symbol(HmiIcon.Rows, Blue, 28), 0, 0);
        toolbar.Controls.Add(Caption("零件绑定明细（最新在上）", uiTheme.SectionFontSize + 2, Navy), 1, 0);
        var refresh = Tool("刷新", HmiIcon.Refresh);
        refresh.Click += (_, _) =>
        {
            if (scanResultsGrid.RowCount > 0) scanResultsGrid.FirstDisplayedScrollingRowIndex = 0;
            scanResultsGrid.Refresh();
            barcodeInput.Focus();
        };
        hints.SetToolTip(refresh, "刷新明细并返回最新一行");
        var history = Tool("作业记录", HmiIcon.History);
        history.Click += (_, _) => ShowHistory();
        toolbar.Controls.Add(refresh, 2, 0);
        toolbar.Controls.Add(history, 3, 0);
        details.Controls.Add(toolbar, 0, 0);
        scanResultsGrid.Dock = DockStyle.Fill;
        scanResultsGrid.AllowUserToAddRows = false;
        scanResultsGrid.AllowUserToDeleteRows = false;
        scanResultsGrid.AllowUserToResizeRows = false;
        scanResultsGrid.AutoGenerateColumns = false;
        scanResultsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        scanResultsGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
        scanResultsGrid.BackgroundColor = uiTheme.CardBackground;
        scanResultsGrid.BorderStyle = BorderStyle.None;
        scanResultsGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        scanResultsGrid.GridColor = Border;
        scanResultsGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        scanResultsGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        scanResultsGrid.RowTemplate.MinimumHeight = Px(uiLayout.GridRowHeight);
        scanResultsGrid.Font = new Font(uiTheme.FontFamily, uiTheme.GridFontSize);
        scanResultsGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = uiTheme.GridHeaderBackground,
            ForeColor = Navy,
            Font = new Font(uiTheme.FontFamily, uiTheme.GridFontSize, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleCenter,
            WrapMode = DataGridViewTriState.True,
            Padding = new Padding(6, 5, 6, 5)
        };
        scanResultsGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            ForeColor = uiTheme.TextPrimary,
            SelectionBackColor = uiTheme.GridSelectionBackground,
            SelectionForeColor = Navy,
            Alignment = DataGridViewContentAlignment.MiddleCenter,
            WrapMode = DataGridViewTriState.True,
            Padding = new Padding(Px(2), Px(4), Px(2), Px(4))
        };
        scanResultsGrid.EnableHeadersVisualStyles = false;
        scanResultsGrid.ReadOnly = true;
        scanResultsGrid.RowHeadersVisible = true;
        scanResultsGrid.RowHeadersWidth = Px(56);
        scanResultsGrid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        scanResultsGrid.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText;
        scanResultsGrid.CellPainting += PaintRowNumber;
        scanResultsGrid.Paint += PaintEmpty;
        scanResultsGrid.RowsAdded += (_, _) => scanResultsGrid.Invalidate();
        scanResultsGrid.RowsRemoved += (_, _) => scanResultsGrid.Invalidate();
        scanResultsGrid.Resize += (_, _) => scanResultsGrid.Invalidate();
        scanResultsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        scanResultsGrid.Columns.Add(CreateGridColumn("steelBatchNo", "钢印批次号", 90));
        scanResultsGrid.Columns.Add(CreateGridColumn("productPartNo", "零件号", 110));
        scanResultsGrid.Columns.Add(CreateGridColumn("productBatchNo", "批次号", 90));
        scanResultsGrid.Columns.Add(CreateGridColumn("serialNo", "流水号", 70));
        scanResultsGrid.Columns.Add(CreateGridColumn("traceCode", "精确追溯码", 170));
        scanResultsGrid.Columns.Add(CreateGridColumn("bushingPartNo", "衬套零件号", 110));
        scanResultsGrid.Columns.Add(CreateGridColumn("bushingSupplierCode", "衬套厂商代码", 100));
        var batchColumn = CreateGridColumn("bushingBatchNo", "衬套批次号", 122);
        batchColumn.MinimumWidth = Px(108);
        scanResultsGrid.Columns.Add(batchColumn);

        operationHistory.Items.Add("暂无扫描记录");
        var border = Card(Paper, Paper, Border, 2);
        border.Controls.Add(scanResultsGrid);
        details.Controls.Add(border, 0, 1);
        card.Controls.Add(details);
        return card;
    }

    private HmiButton Tool(string caption, HmiIcon icon) => new()
    {
        Text = caption,
        Icon = icon,
        Font = Face(uiTheme.BodyFontSize + 1),
        BackColor = Paper,
        ForeColor = Navy,
        Edge = Border,
        Surface = PageBackground,
        Radius = Px(uiLayout.CornerRadius - 1),
        Margin = new Padding(Px(8), Px(5), 0, Px(5))
    };

    private void ShowHistory()
    {
        using var dialog = new Form
        {
            Text = "本次作业记录",
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(Px(680), Px(360)),
            Font = Font,
            Padding = new Padding(Px(12)),
            BackColor = Paper
        };
        operationHistory.Dock = DockStyle.Fill;
        operationHistory.HorizontalScrollbar = true;
        operationHistory.ForeColor = Navy;
        operationHistory.BorderStyle = BorderStyle.None;
        dialog.Controls.Add(operationHistory);
        dialog.ShowDialog(this);
        dialog.Controls.Remove(operationHistory);
        barcodeInput.Focus();
    }

    private void PaintRowNumber(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.ColumnIndex != -1 || e.Graphics == null) return;
        var bounds = e.CellBounds;
        using var fill = new SolidBrush(e.RowIndex < 0 ? uiTheme.GridHeaderBackground :
            e.State.HasFlag(DataGridViewElementStates.Selected) ? uiTheme.GridSelectionBackground : Paper);
        e.Graphics.FillRectangle(fill, bounds);
        using var pen = new Pen(Border);
        e.Graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        TextRenderer.DrawText(e.Graphics, e.RowIndex < 0 ? "序号" : (e.RowIndex + 1).ToString(),
            scanResultsGrid.ColumnHeadersDefaultCellStyle.Font, bounds, Navy,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        e.Handled = true;
    }

    private void PaintEmpty(object? sender, PaintEventArgs e)
    {
        if (scanResultsGrid.RowCount > 0) return;
        int top = scanResultsGrid.ColumnHeadersHeight + 2;
        int h = scanResultsGrid.ClientSize.Height - top;
        int w = scanResultsGrid.ClientSize.Width;
        var title = Face(uiTheme.SectionFontSize + 1);
        var caption = Face(uiTheme.BodyFontSize, FontStyle.Regular);
        if (h < title.Height) return;
        int d = Math.Clamp(h - title.Height - caption.Height - Px(44), 0, Px(84));
        if (d < Px(30)) d = 0;
        bool showHint = h >= title.Height + caption.Height + Px(14);
        int y = top + (h - title.Height - (showHint ? caption.Height + Px(6) : 0) - (d > 0 ? d + Px(12) : 0)) / 2;
        if (d > 0)
        {
            HmiArt.Draw(e.Graphics, HmiIcon.Empty, new Rectangle((w - d) / 2, y, d, d), ControlPaint.Light(HmiMutedText));
            y += d + Px(12);
        }
        TextRenderer.DrawText(e.Graphics, "暂无绑定记录", title, new Rectangle(0, y, w, title.Height), HmiMutedText, TextFormatFlags.HorizontalCenter);
        if (showHint)
            TextRenderer.DrawText(e.Graphics, "请先扫描车架二维码，再按提示扫描钢印、零件号和衬套二维码", caption,
                new Rectangle(0, y + title.Height + Px(6), w, caption.Height), HmiMutedText, TextFormatFlags.HorizontalCenter);
    }

    private Control BuildFooter()
    {
        var bar = Table(PageBackground, [100, -Px(330)], 100);
        bar.Padding = new Padding(Px(12), 0, Px(12), 0);
        bar.Controls.Add(Caption(network.Text, uiTheme.BodyFontSize, network.ForeColor == uiTheme.Warning ? uiTheme.Error : Navy, topOperationLabel), 0, 0);
        var keys = Table(PageBackground, [-Px(40), 34, -Px(62), 33, -Px(44), 33], 100);
        void Key(int col, string key, string label)
        {
            var box = Card(Paper, PageBackground, Border, 1);
            keys.Resize += (_, _) =>
            {
                int space = Math.Max(0, (keys.Height - Px(30)) / 2);
                box.Margin = new Padding(0, space, 0, space);
            };
            box.Controls.Add(Caption(key, uiTheme.BodyFontSize, Navy, null, ContentAlignment.MiddleCenter));
            keys.Controls.Add(box, col, 0);
            keys.Controls.Add(Caption("  " + label, uiTheme.BodyFontSize, Navy), col + 1, 0);
        }
        Key(0, "F1", "提示");
        Key(2, "Enter", "确认");
        Key(4, "Esc", "清除");
        bar.Controls.Add(keys, 1, 0);
        return bar;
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
            ForeColor = uiTheme.TextMuted,
            Font = new Font(uiTheme.FontFamily, uiTheme.SectionFontSize),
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
                BackColor = key is "退格" or "清除" ? PageBackground : PaleBlue,
                ForeColor = key is "退格" or "清除" ? HmiMutedText : Navy,
                Font = new Font(uiTheme.FontFamily, key.Length > 1 ? uiTheme.BodyFontSize : 12F, FontStyle.Bold),
                Margin = new Padding(3),
                Cursor = Cursors.Hand
            };
            button.Click += (_, _) => KeypadClick(key);
            keypad.Controls.Add(button);
        }
        return keypad;
    }

    private Panel CreateCardPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = uiTheme.CardBackground,
            Margin = new Padding(0)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(uiTheme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    private Label CreateSectionTitle(string text)
    {
        return new Label
        {
            Text = text,
            ForeColor = uiTheme.TextPrimary,
            Font = new Font(uiTheme.FontFamily, uiTheme.SectionFontSize, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private DataGridViewTextBoxColumn CreateGridColumn(string name, string headerText, float fillWeight)
    {
        return new DataGridViewTextBoxColumn
        {
            Name = name,
            DataPropertyName = name,
            HeaderText = headerText,
            FillWeight = fillWeight,
            MinimumWidth = Px(72),
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
    }

}
