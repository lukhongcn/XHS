using System.Globalization;
using System.Net.NetworkInformation;
using WXPDA.Ui;

namespace WXPDA;

public sealed partial class MainForm : Form
{
    private const string InboundOperation = "扫码入库";

    private readonly UiTheme uiTheme;
    private readonly UiLayout uiLayout;

    private Color Navy => uiTheme.TextPrimary;
    private Color Blue => uiTheme.Primary;
    private Color PaleBlue => uiTheme.SecondarySurface;
    private Color Border => uiTheme.Border;
    private Color PageBackground => uiTheme.PageBackground;
    private Color InputYellow => uiTheme.InputBackground;
    private Color HmiMutedText => uiTheme.TextMuted;

    private readonly TextBox barcodeInput = new();
    private readonly HmiFeedback statusLabel = new();
    private readonly Label clockLabel = new();
    private readonly Label headerOperationLabel = new();
    private readonly Label topOperationLabel = new();
    private readonly ListBox operationHistory = new();
    private readonly DataGridView scanResultsGrid = new();
    private readonly System.Windows.Forms.Timer clockTimer = new();
    private readonly Dictionary<string, Button> menuButtons = new();
    private readonly WxpdaPartMasterService partMasterService = new();
    private readonly WxpdaFailureService failureService = new();
    private readonly WxpdaScanService scanService = new();
    private readonly HmiButton startProcessingButton = new() { Icon = HmiIcon.Play, Enabled = false };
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
    private WxpdaPartMasterItem? currentPartCodeItem;
    private readonly Dictionary<string, int> scannedChildCounts = new(StringComparer.OrdinalIgnoreCase);

    public MainForm()
    {
        uiTheme = UiTheme.Load(Path.Combine(AppContext.BaseDirectory, "Data", "ui-theme.json"));
        uiLayout = UiLayout.Load(Path.Combine(AppContext.BaseDirectory, "Data", "ui-layout.json"));
        Text = uiLayout.Title;
        AutoScaleMode = AutoScaleMode.None;
        ConfigureStartupWindow();
        BackColor = PageBackground;
        Font = new Font(uiTheme.FontFamily, uiTheme.BodyFontSize);
        KeyPreview = true;
        DoubleBuffered = true;

        BuildLayout();
        StartClock();
        Shown += (_, _) => barcodeInput.Focus();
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
            statusLabel.ForeColor = uiTheme.Error;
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
            statusLabel.ForeColor = uiTheme.Error;
            barcodeInput.SelectAll();
            barcodeInput.Focus();
            return;
        }

        if (currentOperation == InboundOperation
            && !productMasterResolved
            && decoded == null)
        {
            await SaveFailureAsync(
                value,
                "ASSEMBLY",
                "InvalidBarcode",
                "成品标签必须符合 WXPDA 成品二维码规则。",
                "Product",
                25,
                WxpdaBarcodeRule.RuleName,
                null,
                null);
            statusLabel.Text = $"成品标签不符合规则：{WxpdaBarcodeRule.RuleName}";
            statusLabel.ForeColor = uiTheme.Error;
            MessageBox.Show(
                $"请扫描符合规则的成品标签：\n{WxpdaBarcodeRule.RuleName}",
                "成品标签格式错误",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            barcodeInput.SelectAll();
            barcodeInput.Focus();
            return;
        }

        if (decoded != null && currentOperation == InboundOperation && !productMasterResolved)
        {
            partMasterLookupInProgress = true;
            cancelScanButton.Enabled = false;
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
                    statusLabel.ForeColor = uiTheme.Error;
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
                currentPartCodeItem = null;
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
                statusLabel.ForeColor = uiTheme.Success;
                scanPromptLabel.Text = "请扫描钢印日期";
                barcodeInput.Clear();
                barcodeInput.Focus();
                return;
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
                statusLabel.ForeColor = uiTheme.Error;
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
                cancelScanButton.Enabled = true;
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
                statusLabel.ForeColor = uiTheme.Error;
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
            statusLabel.ForeColor = uiTheme.Success;
            scanPromptLabel.Text = "请扫描零件码";
            barcodeInput.Clear();
            barcodeInput.Focus();
            return;
        }

        if (decoded == null
            && currentOperation == InboundOperation
            && productMasterResolved
            && currentProductMaster != null
            && currentGridRowIndex >= 0
            && !string.IsNullOrWhiteSpace(GetGridCellValue(currentGridRowIndex, "steelBatchNo")))
        {
            if (currentPartCodeItem != null)
            {
                await SaveFailureAsync(
                    value,
                    "PART",
                    "InvalidScanOrder",
                    "当前零件码已确认，请先扫描对应的衬套二维码。",
                    "PartCode",
                    null,
                    "WXPDA零件码",
                    value,
                    null);
                statusLabel.Text = "当前零件码已确认，请先扫描衬套二维码";
                statusLabel.ForeColor = uiTheme.Error;
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            bool isCurrentProductPart = string.Equals(
                    currentProductMaster.JhsPartNo,
                    value,
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    currentProductMaster.CustomerMaterialNo,
                    value,
                    StringComparison.OrdinalIgnoreCase);
            if (!isCurrentProductPart)
            {
                await SaveFailureAsync(
                    value,
                    "PART",
                    "PartCodeNotFound",
                    "扫描的零件码与当前成品不匹配。",
                    "PartCode",
                    null,
                    "WXPDA零件码",
                    value,
                    null);
                statusLabel.Text = $"零件码不符合当前产品：{value}";
                statusLabel.ForeColor = uiTheme.Error;
                MessageBox.Show(
                    $"零件码与当前成品不匹配：\n{value}",
                    "零件码不匹配",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            // 第 3 步扫描的是当前成品零件号，不是衬套子件号。
            // 后续第 4 步才根据当前成品的 Children 校验衬套二维码。
            currentPartCodeItem = currentProductMaster;
            AddScanDraft(
                "PART",
                value,
                null,
                "WXPDA零件码",
                "PartCode");
            operationHistory.Items.Insert(
                0,
                $"{DateTime.Now:HH:mm:ss}  [WXPDA零件码] {value}");
            statusLabel.Text = $"零件码已匹配：{value}，请扫描衬套二维码";
            statusLabel.ForeColor = uiTheme.Success;
            scanPromptLabel.Text = "请扫描衬套二维码";
            UpdateStartProcessingState();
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
                    "请先扫描钢印批次号和零件码，再扫描衬套二维码。",
                    "Bushing",
                    null,
                    decoded.RuleName,
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = "请先扫描钢印批次号和零件码，再扫描衬套二维码";
                statusLabel.ForeColor = uiTheme.Error;
                MessageBox.Show(
                    "请先扫描钢印批次号和零件码，再扫描衬套二维码。",
                    "扫描顺序错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            WxpdaPartMasterItem? child = FindChildPart(currentProductMaster, decoded.MaterialNo);
            if (currentPartCodeItem == null)
            {
                if (child != null)
                {
                    string repeatedChildKey = GetPartMasterKey(child, decoded.MaterialNo);
                    int repeatedRequiredQuantity = Math.Max(1, child.ComponentQuantity ?? 1);
                    int repeatedScannedQuantity = scannedChildCounts.TryGetValue(repeatedChildKey, out int repeatedCount)
                        ? repeatedCount
                        : 0;
                    if (repeatedScannedQuantity >= repeatedRequiredQuantity)
                    {
                        await SaveFailureAsync(
                            value,
                            "BUSHING",
                            "ChildQuantityExceeded",
                            $"衬套已达到配方数量：{repeatedScannedQuantity}/{repeatedRequiredQuantity}，不允许继续扫描。",
                            "Bushing",
                            null,
                            decoded.RuleName,
                            decoded.MaterialNo,
                            decoded.BatchNo);
                        statusLabel.Text = $"衬套数量已达到配方数量：{repeatedScannedQuantity}/{repeatedRequiredQuantity}";
                        statusLabel.ForeColor = uiTheme.Error;
                        MessageBox.Show(
                            $"衬套 {decoded.MaterialNo} 已达到配方数量 {repeatedRequiredQuantity}，不能继续扫描。",
                            "衬套数量超限",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        barcodeInput.SelectAll();
                        barcodeInput.Focus();
                        return;
                    }
                }

                await SaveFailureAsync(
                    value,
                    "BUSHING",
                    "MissingPartCode",
                    "请先扫描零件码，再扫描衬套二维码。",
                    "Bushing",
                    null,
                    decoded.RuleName,
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = "请先扫描零件码，再扫描衬套二维码";
                statusLabel.ForeColor = uiTheme.Error;
                MessageBox.Show(
                    "请先扫描零件码，再扫描衬套二维码。",
                    "扫描顺序错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            if (child == null)
            {
                await SaveFailureAsync(
                    value,
                    "BUSHING",
                    "ChildPartNotFound",
                    "扫描的衬套零件号不在当前产品主数据的衬套清单中。",
                    "Bushing",
                    null,
                    decoded.RuleName,
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = $"衬套不符合当前产品：{decoded.MaterialNo}";
                statusLabel.ForeColor = uiTheme.Error;
                MessageBox.Show(
                    $"衬套零件号不在当前产品的衬套清单中：\n{decoded.MaterialNo}",
                    "衬套不匹配",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            string selectedPartKey = GetPartMasterKey(currentPartCodeItem, string.Empty);
            string scannedParentKey = child.ParentPartNo
                ?? GetPartMasterKey(currentProductMaster, string.Empty);
            if (!string.Equals(selectedPartKey, scannedParentKey, StringComparison.OrdinalIgnoreCase))
            {
                await SaveFailureAsync(
                    value,
                    "BUSHING",
                    "PartCodeMismatch",
                    $"衬套二维码与当前零件码不匹配：{selectedPartKey}。",
                    "Bushing",
                    null,
                    decoded.RuleName,
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = $"衬套与当前零件码不匹配：{selectedPartKey}";
                statusLabel.ForeColor = uiTheme.Error;
                MessageBox.Show(
                    $"当前零件码为 {selectedPartKey}，不能扫描 {decoded.MaterialNo} 的衬套。",
                    "衬套与零件码不匹配",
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
                    "BUSHING",
                    "ChildQuantityExceeded",
                    $"衬套已达到配方数量：{scannedQuantity}/{requiredQuantity}，不允许继续扫描。",
                    "Bushing",
                    null,
                    decoded.RuleName,
                    decoded.MaterialNo,
                    decoded.BatchNo);
                statusLabel.Text = $"衬套数量已完成：{scannedQuantity}/{requiredQuantity}";
                statusLabel.ForeColor = uiTheme.Error;
                MessageBox.Show(
                    $"衬套 {decoded.MaterialNo} 已达到配方数量 {requiredQuantity}，不能重复扫描。",
                    "衬套数量已完成",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                barcodeInput.SelectAll();
                barcodeInput.Focus();
                return;
            }

            scannedChildCounts[childKey] = scannedQuantity + 1;
            FillBushingRow(child, decoded);
            AddScanDraft(
                "BUSHING",
                value,
                null,
                decoded.RuleName,
                "Bushing");
            operationHistory.Items.Insert(
                0,
                $"{DateTime.Now:HH:mm:ss}  [WXPDA衬套二维码] {decoded.MaterialNo} / {decoded.SupplierCode} / {decoded.BatchNo}");
            statusLabel.Text = requiredQuantity > 1
                ? $"衬套已匹配并填入：{decoded.MaterialNo}（{scannedQuantity + 1}/{requiredQuantity}），等待下一次扫描"
                : $"衬套已匹配并填入：{decoded.MaterialNo}，等待下一次扫描";
            UpdateStartProcessingState();
            statusLabel.ForeColor = uiTheme.Success;
            scanPromptLabel.Text = startProcessingButton.Enabled
                ? "配方已完成，请开始加工"
                : "请继续扫描衬套二维码";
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
        statusLabel.ForeColor = uiTheme.Success;
        barcodeInput.Clear();
        barcodeInput.Focus();
    }

    private void ClearInput()
    {
        barcodeInput.Clear();
        saved = false;
        productMasterResolved = false;
        currentGridRowIndex = -1;
        currentProductMaster = null;
        currentPartCodeItem = null;
        scannedChildCounts.Clear();
        scanDrafts.Clear();
        startProcessingButton.Enabled = false;
        ResetCustomerSummary();
        scanPromptLabel.Text = "请扫描成品标签";
        statusLabel.Text = "就绪，请扫描成品标签";
        statusLabel.ForeColor = uiTheme.Success;
        barcodeInput.Focus();
    }

    private void SelectOperation(string operation)
    {
        currentOperation = operation;
        headerOperationLabel.Text = $"作业模式   {currentOperation}";

        saved = false;
        productMasterResolved = false;
        currentGridRowIndex = -1;
        currentProductMaster = null;
        currentPartCodeItem = null;
        scannedChildCounts.Clear();
        scanDrafts.Clear();
        startProcessingButton.Enabled = false;
        ResetCustomerSummary();
        scanPromptLabel.Text = operation == InboundOperation
            ? "请扫描成品标签"
            : $"请扫描{operation}";
        foreach (var button in menuButtons.Values)
        {
            button.BackColor = Color.White;
            button.ForeColor = uiTheme.TextMuted;
        }
        menuButtons[operation].BackColor = Blue;
        menuButtons[operation].ForeColor = Color.White;
        statusLabel.Text = operation == InboundOperation
            ? $"已切换至“{operation}”，当前规则：{WxpdaBarcodeRule.RuleName}"
            : $"已切换至“{operation}”，请扫描条码";
        statusLabel.ForeColor = uiTheme.Success;
        barcodeInput.Focus();
    }

    private void ShowHelp()
    {
        MessageBox.Show(
            "操作方式：\n\n1. 扫描或输入成品标签，按 Enter 确认。\n2. 依次扫描钢印批次、零件码和衬套二维码。\n3. 按 Esc 重置当前输入和作业，已显示的明细会保留。\n4. 按 F1 查看本提示。",
            "WXPDA 操作提示",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        barcodeInput.Focus();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        NetworkChange.NetworkAvailabilityChanged -= NetworkChanged;
        hints.Dispose();
        operationHistory.Dispose();
        foreach (var font in fonts.Values) font.Dispose();
        clockTimer.Stop();
        clockTimer.Dispose();
        base.OnFormClosed(e);
    }

    private void AddProductRow(WxpdaBarcodeResult decoded, string rawValue)
    {
        scanResultsGrid.Rows.Insert(0);
        currentGridRowIndex = 0;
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
            string[] productColumns =
            {
                "steelBatchNo",
                "productPartNo",
                "productBatchNo",
                "serialNo",
                "traceCode"
            };
            Dictionary<string, object?> productValues = productColumns.ToDictionary(
                columnName => columnName,
                columnName => (object?)scanResultsGrid.Rows[currentGridRowIndex].Cells[columnName].Value);
            scanResultsGrid.Rows.Insert(0);
            currentGridRowIndex = 0;
            foreach (string columnName in productColumns)
            {
                scanResultsGrid.Rows[currentGridRowIndex].Cells[columnName].Value = productValues[columnName];
            }
        }

        string bushingPartNo = child.JhsPartNo
            ?? child.CustomerMaterialNo
            ?? child.ErpPartNo
            ?? decoded.MaterialNo;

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
            statusLabel.ForeColor = uiTheme.Success;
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
            return true;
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
            saved = true;
            statusLabel.Text = "扫描记录保存成功，已开始加工";
            statusLabel.ForeColor = uiTheme.Success;
            operationHistory.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  开始加工成功");
            MessageBox.Show(
                "扫描记录保存成功，已开始加工。",
                "开始加工",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            ClearAfterSuccessfulSave();
        }
        catch (Exception ex)
        {
            startProcessingButton.Enabled = true;
            statusLabel.Text = "开始加工失败";
            statusLabel.ForeColor = uiTheme.Error;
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

    private void ClearAfterSuccessfulSave()
    {
        scanResultsGrid.Rows.Clear();
        operationHistory.Items.Clear();
        operationHistory.Items.Add("暂无扫描记录");
        ClearInput();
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
