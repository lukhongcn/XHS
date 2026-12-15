using System.Drawing;
using System.Text.Json;

namespace WXPDA.Ui;

public sealed class UiTheme
{
    public Color OnPrimary { get; init; } = Color.White;
    public Color Accent { get; init; } = Color.FromArgb(92, 199, 255);
    public Color PageBackground { get; init; } = Color.FromArgb(245, 247, 251);
    public Color HeaderBackground { get; init; } = Color.FromArgb(20, 45, 82);
    public Color Primary { get; init; } = Color.FromArgb(8, 102, 232);
    public Color Success { get; init; } = Color.FromArgb(22, 163, 74);
    public Color Error { get; init; } = Color.FromArgb(220, 38, 38);
    public Color Warning { get; init; } = Color.FromArgb(245, 158, 11);
    public Color TextPrimary { get; init; } = Color.FromArgb(23, 43, 77);
    public Color TextMuted { get; init; } = Color.FromArgb(75, 85, 99);
    public Color CardBackground { get; init; } = Color.White;
    public Color Border { get; init; } = Color.FromArgb(217, 226, 240);
    public Color InputBackground { get; init; } = Color.FromArgb(255, 251, 220);
    public Color SecondarySurface { get; init; } = Color.FromArgb(235, 243, 255);
    public Color GridHeaderBackground { get; init; } = Color.FromArgb(231, 237, 243);
    public Color GridSelectionBackground { get; init; } = Color.FromArgb(224, 237, 249);
    public string FontFamily { get; init; } = "Microsoft YaHei UI";
    public float BodyFontSize { get; init; } = 9F;
    public float SectionFontSize { get; init; } = 10F;
    public float ScanInputFontSize { get; init; } = 15F;
    public float GridFontSize { get; init; } = 10F;
    public float TitleFontSize { get; init; } = 14F;
    public float ValueFontSize { get; init; } = 15F;

    public static UiTheme Load(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return new UiTheme();
            }

            UiThemeFile? definition = JsonSerializer.Deserialize<UiThemeFile>(
                File.ReadAllText(filePath),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (definition == null)
            {
                return new UiTheme();
            }

            var defaults = new UiTheme();
            return new UiTheme
            {
                OnPrimary = ParseColor(definition.Colors.OnPrimary, defaults.OnPrimary),
                Accent = ParseColor(definition.Colors.Accent, defaults.Accent),
                PageBackground = ParseColor(definition.Colors.PageBackground, defaults.PageBackground),
                HeaderBackground = ParseColor(definition.Colors.HeaderBackground, defaults.HeaderBackground),
                Primary = ParseColor(definition.Colors.Primary, defaults.Primary),
                Success = ParseColor(definition.Colors.Success, defaults.Success),
                Error = ParseColor(definition.Colors.Error, defaults.Error),
                Warning = ParseColor(definition.Colors.Warning, defaults.Warning),
                TextPrimary = ParseColor(definition.Colors.TextPrimary, defaults.TextPrimary),
                TextMuted = ParseColor(definition.Colors.TextMuted, defaults.TextMuted),
                CardBackground = ParseColor(definition.Colors.CardBackground, defaults.CardBackground),
                Border = ParseColor(definition.Colors.Border, defaults.Border),
                InputBackground = ParseColor(definition.Colors.InputBackground, defaults.InputBackground),
                SecondarySurface = ParseColor(definition.Colors.SecondarySurface, defaults.SecondarySurface),
                GridHeaderBackground = ParseColor(definition.Colors.GridHeaderBackground, defaults.GridHeaderBackground),
                GridSelectionBackground = ParseColor(definition.Colors.GridSelectionBackground, defaults.GridSelectionBackground),
                FontFamily = string.IsNullOrWhiteSpace(definition.Typography.FontFamily)
                    ? "Microsoft YaHei UI"
                    : definition.Typography.FontFamily,
                BodyFontSize = PositiveOrDefault(definition.Typography.BodySize, 9F),
                SectionFontSize = PositiveOrDefault(definition.Typography.SectionSize, 10F),
                ScanInputFontSize = PositiveOrDefault(definition.Typography.ScanInputSize, 15F),
                GridFontSize = PositiveOrDefault(definition.Typography.GridSize, 10F),
                TitleFontSize = PositiveOrDefault(definition.Typography.TitleSize, 14F),
                ValueFontSize = PositiveOrDefault(definition.Typography.ValueSize, 15F)
            };
        }
        catch (Exception)
        {
            return new UiTheme();
        }
    }

    private static float PositiveOrDefault(float value, float fallback)
    {
        return value is >= 7 and <= 32 ? value : fallback;
    }

    private static Color ParseColor(string? value, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        try
        {
            return ColorTranslator.FromHtml(value);
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    private sealed class UiThemeFile
    {
        public UiThemeColors Colors { get; set; } = new();
        public UiThemeTypography Typography { get; set; } = new();
    }

    private sealed class UiThemeColors
    {
        public string OnPrimary { get; set; } = "#FFFFFF";
        public string Accent { get; set; } = "#5CC7FF";
        public string PageBackground { get; set; } = "#F5F7FB";
        public string HeaderBackground { get; set; } = "#142D52";
        public string Primary { get; set; } = "#0866E8";
        public string Success { get; set; } = "#16A34A";
        public string Error { get; set; } = "#DC2626";
        public string Warning { get; set; } = "#F59E0B";
        public string TextPrimary { get; set; } = "#172B4D";
        public string TextMuted { get; set; } = "#4B5563";
        public string CardBackground { get; set; } = "#FFFFFF";
        public string Border { get; set; } = "#D9E2F0";
        public string InputBackground { get; set; } = "#FFFBDC";
        public string SecondarySurface { get; set; } = "#EBF3FF";
        public string GridHeaderBackground { get; set; } = "#E7EDF3";
        public string GridSelectionBackground { get; set; } = "#E0EDF9";
    }

    private sealed class UiThemeTypography
    {
        public string FontFamily { get; set; } = "Microsoft YaHei UI";
        public float BodySize { get; set; } = 9F;
        public float SectionSize { get; set; } = 10F;
        public float ScanInputSize { get; set; } = 15F;
        public float GridSize { get; set; } = 10F;
        public float TitleSize { get; set; } = 14F;
        public float ValueSize { get; set; } = 15F;
    }
}
