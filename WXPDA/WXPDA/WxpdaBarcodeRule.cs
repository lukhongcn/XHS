using System.Text.RegularExpressions;

namespace WXPDA;

internal static class WxpdaBarcodeRule
{
    public const string RuleName = "WXPDA衬套二维码";
    public const string LabelType = "PackingPartScan";

    private static readonly Regex DecoderRegex = new(
        @"^10#(?<MaterialNo>[A-Z0-9-]+)\$11#(?<SupplierCode>[A-Za-z0-9-]+)\$12#(?<BatchNo>[0-9]{8,12})(?:\$33#(?<QrCode>[A-Za-z0-9-]+))?\$$",
        RegexOptions.CultureInvariant);

    public static bool TryDecode(string rawCode, out WxpdaBarcodeResult result)
    {
        result = null!;
        string code = (rawCode ?? string.Empty).Trim();
        Match match = DecoderRegex.Match(code);
        if (!match.Success)
        {
            return false;
        }

        result = new WxpdaBarcodeResult(
            RuleName,
            match.Groups["MaterialNo"].Value,
            match.Groups["SupplierCode"].Value,
            match.Groups["BatchNo"].Value,
            match.Groups["QrCode"].Success ? match.Groups["QrCode"].Value : null);
        return true;
    }
}

internal sealed class WxpdaBarcodeResult
{
    public WxpdaBarcodeResult(
        string ruleName,
        string materialNo,
        string supplierCode,
        string batchNo,
        string? qrCode)
    {
        RuleName = ruleName;
        MaterialNo = materialNo;
        SupplierCode = supplierCode;
        BatchNo = batchNo;
        QrCode = qrCode;
    }

    public string RuleName { get; }
    public string MaterialNo { get; }
    public string SupplierCode { get; }
    public string BatchNo { get; }
    public string? QrCode { get; }
}
