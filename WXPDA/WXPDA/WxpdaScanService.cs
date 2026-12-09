using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace WXPDA;

internal sealed class WxpdaScanService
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

    public async Task SaveScansAsync(
        string bindingTaskId,
        IReadOnlyList<WxpdaScanDraft> drafts)
    {
        if (drafts == null || drafts.Count == 0)
        {
            throw new InvalidOperationException("没有可保存的扫描记录。");
        }

        WxpdaSettings settings = LoadSettings();
        WxpdaScanApiSettings apiSettings = settings.ScanApi;
        string baseUrl = apiSettings.BaseUrl.TrimEnd('/');
        string apiPath = (apiSettings.Path ?? string.Empty).TrimStart('/');
        Uri endpoint = new($"{baseUrl}/{apiPath}");
        string scanUser = string.IsNullOrWhiteSpace(apiSettings.OperatorName)
            ? Environment.UserName
            : apiSettings.OperatorName.Trim();

        for (int index = 0; index < drafts.Count; index++)
        {
            WxpdaScanDraft draft = drafts[index];
            string requestJson = JsonSerializer.Serialize(
                new
                {
                    request = new
                    {
                        FlowCode = "WXPDA_BUSHING",
                        BindingTaskId = bindingTaskId,
                        StepCode = draft.StepCode,
                        SeqNo = index + 1,
                        ScanContent = draft.ScanContent,
                        RuleId = draft.RuleId,
                        RuleName = draft.RuleName,
                        BarcodeType = draft.BarcodeType,
                        Status = "已完成",
                        ScanUser = scanUser,
                        DeviceInfo = apiSettings.DeviceInfo,
                        ClientIp = apiSettings.ClientIp,
                        ScanTime = draft.ScanTime.ToString("O")
                    }
                },
                new JsonSerializerOptions { PropertyNamingPolicy = null });

            using var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await httpClient.PostAsync(endpoint, content);
            string responseText = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"扫描记录 API 返回 HTTP {(int)response.StatusCode}：{response.ReasonPhrase}");
            }

            (bool success, string message) = ParseResponse(responseText);
            if (!success)
            {
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(message) ? "扫描记录保存失败。" : message);
            }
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
        if (settings?.ScanApi == null || string.IsNullOrWhiteSpace(settings.ScanApi.BaseUrl))
        {
            throw new InvalidOperationException("WXPDA 设置 JSON 缺少扫描记录 API 地址。");
        }

        return settings;
    }

    private static (bool Success, string Message) ParseResponse(string responseText)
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
            return (false, string.Empty);
        }

        bool success = false;
        string message = string.Empty;
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, "Success", StringComparison.OrdinalIgnoreCase))
            {
                success = property.Value.ValueKind == JsonValueKind.True;
            }
            else if (string.Equals(property.Name, "Message", StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.String)
            {
                message = property.Value.GetString() ?? string.Empty;
            }
        }

        return (success, message);
    }
}

internal sealed class WxpdaScanDraft
{
    public string StepCode { get; init; } = string.Empty;
    public string ScanContent { get; init; } = string.Empty;
    public int? RuleId { get; init; }
    public string? RuleName { get; init; }
    public string? BarcodeType { get; init; }
    public DateTime ScanTime { get; init; }
}
