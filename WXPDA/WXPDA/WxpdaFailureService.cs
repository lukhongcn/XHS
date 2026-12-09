using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace WXPDA;

internal sealed class WxpdaFailureService
{
    private static readonly JsonSerializerOptions SettingsJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string settingsPath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "wxpda-settings.json");

    private readonly HttpClient httpClient = new();

    public async Task SaveAsync(WxpdaFailureRequest request)
    {
        WxpdaSettings settings = LoadSettings();
        WxpdaFailureApiSettings apiSettings = settings.FailureApi;
        request.OperatorName = string.IsNullOrWhiteSpace(request.OperatorName)
            ? apiSettings.OperatorName
            : request.OperatorName;
        request.DeviceInfo = string.IsNullOrWhiteSpace(request.DeviceInfo)
            ? apiSettings.DeviceInfo
            : request.DeviceInfo;
        request.ClientIp ??= apiSettings.ClientIp;
        string baseUrl = apiSettings.BaseUrl.TrimEnd('/');
        string apiPath = (apiSettings.Path ?? string.Empty).TrimStart('/');
        Uri endpoint = new($"{baseUrl}/{apiPath}");

        string requestJson = JsonSerializer.Serialize(
            new { request },
            new JsonSerializerOptions { PropertyNamingPolicy = null });

        using var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await httpClient.PostAsync(endpoint, content);
        string responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"失败记录 API 返回 HTTP {(int)response.StatusCode}：{response.ReasonPhrase}");
        }

        if (!IsSuccessResponse(responseText))
        {
            throw new InvalidOperationException("失败记录 API 返回保存失败。");
        }
    }

    private WxpdaSettings LoadSettings()
    {
        if (!File.Exists(settingsPath))
        {
            throw new InvalidOperationException("找不到 WXPDA 设置 JSON：" + settingsPath);
        }

        string json = File.ReadAllText(settingsPath, Encoding.UTF8);
        WxpdaSettings? settings = JsonSerializer.Deserialize<WxpdaSettings>(json, SettingsJsonOptions);
        if (settings?.FailureApi == null || string.IsNullOrWhiteSpace(settings.FailureApi.BaseUrl))
        {
            throw new InvalidOperationException("WXPDA 设置 JSON 缺少失败记录 API 地址。");
        }

        return settings;
    }

    private static bool IsSuccessResponse(string responseText)
    {
        using JsonDocument json = JsonDocument.Parse(responseText);
        JsonElement element = json.RootElement;
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty("d", out JsonElement wrapped))
        {
            element = wrapped;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, "Success", StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind == JsonValueKind.True;
            }
        }

        return false;
    }
}

internal sealed class WxpdaFailureRequest
{
    public string BindingTaskId { get; set; } = string.Empty;
    public string? CustomerRawCode { get; set; }
    public string? ScanRawCode { get; set; }
    public string? ScanStage { get; set; }
    public string FailureType { get; set; } = string.Empty;
    public string FailureReason { get; set; } = string.Empty;
    public string? ParsedBarcodeType { get; set; }
    public int? RuleId { get; set; }
    public string? RuleName { get; set; }
    public string? ParsedPartNo { get; set; }
    public string? ParsedBatchNo { get; set; }
    public decimal? ParsedQty { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string DeviceInfo { get; set; } = string.Empty;
    public string? ClientIp { get; set; }
    public string ScanTime { get; set; } = string.Empty;
}
