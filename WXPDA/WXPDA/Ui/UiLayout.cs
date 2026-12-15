using System.Text.Json;

namespace WXPDA.Ui;

// 尺寸以 96 DPI 为基准，栏宽比例使用百分比。
public sealed class UiLayout
{
    public string Title { get; init; } = Application.ProductName ?? AppDomain.CurrentDomain.FriendlyName;
    public int WindowSizePercent { get; init; } = 90;
    public bool RoundedWindow { get; init; } = true;
    public int HeaderHeight { get; init; } = 52;
    public int StepsHeight { get; init; } = 62;
    public int FooterHeight { get; init; } = 48;
    public int ContentPadding { get; init; } = 16;
    public int SectionGap { get; init; } = 14;
    public int CornerRadius { get; init; } = 10;
    public int CustomerPercent { get; init; } = 28;
    public int RightPanelMinimumWidth { get; init; } = 316;
    public int CompactWidth { get; init; } = 1100;
    public int ScanPanelHeight { get; init; } = 128;
    public int StatusPanelHeight { get; init; } = 88;
    public int StatusPercent { get; init; } = 47;
    public int GridToolbarHeight { get; init; } = 56;
    public int GridRowHeight { get; init; } = 40;

    public static UiLayout Load(string filePath)
    {
        var d = new UiLayout();
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(filePath));
            int Read(string section, string key, int fallback, int min, int max)
            {
                var root = document.RootElement;
                return root.ValueKind == JsonValueKind.Object && root.TryGetProperty(section, out var group)
                    && group.ValueKind == JsonValueKind.Object && group.TryGetProperty(key, out var field)
                    && field.ValueKind == JsonValueKind.Number && field.TryGetInt32(out int value)
                    && value >= min && value <= max ? value : fallback;
            }
            var root = document.RootElement;
            var shell = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("shell", out var section)
                ? section : default;
            string? title = shell.ValueKind == JsonValueKind.Object && shell.TryGetProperty("title", out var caption)
                && caption.ValueKind == JsonValueKind.String ? caption.GetString()?.Trim() : null;
            bool rounded = shell.ValueKind == JsonValueKind.Object && shell.TryGetProperty("roundedWindow", out var setting)
                && setting.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? setting.GetBoolean() : d.RoundedWindow;
            return new UiLayout
            {
                Title = string.IsNullOrWhiteSpace(title) ? d.Title : title,
                WindowSizePercent = Read("shell", "windowSizePercent", d.WindowSizePercent, 50, 98),
                RoundedWindow = rounded,
                HeaderHeight = Read("shell", "headerHeight", d.HeaderHeight, 42, 90),
                StepsHeight = Read("shell", "stepsHeight", d.StepsHeight, 40, 96),
                FooterHeight = Read("shell", "footerHeight", d.FooterHeight, 32, 64),
                ContentPadding = Read("shell", "contentPadding", d.ContentPadding, 4, 32),
                SectionGap = Read("shell", "sectionGap", d.SectionGap, 4, 24),
                CornerRadius = Read("shell", "cornerRadius", d.CornerRadius, 1, 16),
                CustomerPercent = Read("mainContent", "customerPercent", d.CustomerPercent, 24, 40),
                RightPanelMinimumWidth = Read("mainContent", "rightPanelMinWidth", d.RightPanelMinimumWidth, 250, 440),
                CompactWidth = Read("mainContent", "compactWidth", d.CompactWidth, 900, 1400),
                ScanPanelHeight = Read("regions", "scanPanelHeight", d.ScanPanelHeight, 100, 180),
                StatusPanelHeight = Read("regions", "statusPanelHeight", d.StatusPanelHeight, 64, 130),
                StatusPercent = Read("regions", "statusPercent", d.StatusPercent, 38, 52),
                GridToolbarHeight = Read("regions", "gridToolbarHeight", d.GridToolbarHeight, 42, 76),
                GridRowHeight = Read("regions", "gridRowHeight", d.GridRowHeight, 30, 72)
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Trace.TraceWarning("界面配置读取失败，采用默认配置。{0}", ex.Message);
            return d;
        }
    }
}
