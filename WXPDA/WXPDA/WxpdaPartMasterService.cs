using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WXPDA;

internal sealed class WxpdaPartMasterService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string partMasterPath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "pressed-bushing-master.json");

    private readonly string settingsPath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "wxpda-settings.json");

    private readonly HttpClient httpClient = new();

    public async Task<WxpdaPartMasterLookupResult> FindAsync(string partNo)
    {
        string normalizedPartNo = (partNo ?? string.Empty).Trim();
        if (normalizedPartNo.Length == 0)
        {
            return WxpdaPartMasterLookupResult.NotFound();
        }

        WxpdaPartMasterDocument document = LoadDocument();
        WxpdaPartMasterItem? localItem = FindItem(document.Items, normalizedPartNo);
        if (localItem != null)
        {
            return WxpdaPartMasterLookupResult.CreateFound(localItem, "本地 JSON");
        }

        WxpdaSettings settings = LoadSettings();
        WxpdaPartMasterItem? apiItem = await QueryApiAsync(settings, normalizedPartNo);
        if (apiItem == null)
        {
            return WxpdaPartMasterLookupResult.NotFound();
        }

        AddToDocument(document, apiItem);
        SaveDocument(document);
        return WxpdaPartMasterLookupResult.CreateFound(apiItem, "PartMaster API，并已写入本地 JSON");
    }

    private WxpdaPartMasterDocument LoadDocument()
    {
        if (!File.Exists(partMasterPath))
        {
            throw new InvalidOperationException("找不到本地产品主数据 JSON：" + partMasterPath);
        }

        string json = File.ReadAllText(partMasterPath, Encoding.UTF8);
        WxpdaPartMasterDocument? document = JsonSerializer.Deserialize<WxpdaPartMasterDocument>(json, JsonOptions);
        if (document == null)
        {
            throw new InvalidOperationException("产品主数据 JSON 格式无效。");
        }

        document.Items ??= new List<WxpdaPartMasterItem>();
        return document;
    }

    private WxpdaSettings LoadSettings()
    {
        if (!File.Exists(settingsPath))
        {
            throw new InvalidOperationException("找不到 WXPDA 设置 JSON：" + settingsPath);
        }

        string json = File.ReadAllText(settingsPath, Encoding.UTF8);
        WxpdaSettings? settings = JsonSerializer.Deserialize<WxpdaSettings>(json, JsonOptions);
        if (settings?.PartMasterApi == null || string.IsNullOrWhiteSpace(settings.PartMasterApi.BaseUrl))
        {
            throw new InvalidOperationException("WXPDA 设置 JSON 缺少 PartMaster API 地址。");
        }

        return settings;
    }

    private async Task<WxpdaPartMasterItem?> QueryApiAsync(WxpdaSettings settings, string partNo)
    {
        WxpdaPartMasterApiSettings apiSettings = settings.PartMasterApi;
        string baseUrl = apiSettings.BaseUrl.TrimEnd('/');
        string apiPath = (apiSettings.Path ?? string.Empty).TrimStart('/');
        Uri endpoint = new($"{baseUrl}/{apiPath}");

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(
                    new
                    {
                        customerabbr = apiSettings.CustomerAbbr,
                        jhspartno = partNo
                    }),
                Encoding.UTF8,
                "application/json")
        };

        using HttpResponseMessage response = await httpClient.SendAsync(request);
        string responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"PartMaster API 返回 HTTP {(int)response.StatusCode}：{response.ReasonPhrase}");
        }

        return ParseApiResponse(responseText);
    }

    private static WxpdaPartMasterItem? ParseApiResponse(string responseText)
    {
        using JsonDocument json = JsonDocument.Parse(responseText);
        JsonElement element = json.RootElement;

        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty("d", out JsonElement wrapped))
        {
            element = wrapped;
        }

        if (element.ValueKind == JsonValueKind.Null
            || element.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            string? nestedJson = element.GetString();
            if (string.IsNullOrWhiteSpace(nestedJson))
            {
                return null;
            }

            using JsonDocument nested = JsonDocument.Parse(nestedJson);
            element = nested.RootElement.Clone();
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (element.TryGetProperty("Success", out JsonElement success)
            && success.ValueKind == JsonValueKind.False)
        {
            return null;
        }

        if (element.TryGetProperty("MainPart", out JsonElement mainPart))
        {
            WxpdaPartMasterItem? mainItem = mainPart.ValueKind == JsonValueKind.Object
                ? JsonSerializer.Deserialize<WxpdaPartMasterItem>(mainPart.GetRawText(), JsonOptions)
                : null;

            if (mainItem == null)
            {
                return null;
            }

            if (element.TryGetProperty("SubParts", out JsonElement subParts)
                && subParts.ValueKind == JsonValueKind.Array)
            {
                mainItem.Children ??= new List<WxpdaPartMasterItem>();
                string? parentPartNo = mainItem.JhsPartNo ?? mainItem.CustomerMaterialNo;

                foreach (JsonElement subPart in subParts.EnumerateArray())
                {
                    WxpdaPartMasterItem? child = subPart.ValueKind == JsonValueKind.Object
                        ? JsonSerializer.Deserialize<WxpdaPartMasterItem>(subPart.GetRawText(), JsonOptions)
                        : null;

                    if (child == null)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(child.ParentPartNo))
                    {
                        child.ParentPartNo = parentPartNo;
                    }

                    string? childPartNo = child.JhsPartNo ?? child.CustomerMaterialNo;
                    if (FindItem(mainItem.Children, childPartNo) == null)
                    {
                        mainItem.Children.Add(child);
                    }
                }
            }

            return mainItem;
        }

        return JsonSerializer.Deserialize<WxpdaPartMasterItem>(element.GetRawText(), JsonOptions);
    }

    private void SaveDocument(WxpdaPartMasterDocument document)
    {
        FileAttributes attributes = File.GetAttributes(partMasterPath);
        if ((attributes & FileAttributes.ReadOnly) != 0)
        {
            throw new InvalidOperationException("本地产品主数据 JSON 是只读文件，请先移除只读属性：" + partMasterPath);
        }

        document.RootCount = document.Items.Count(item => string.IsNullOrWhiteSpace(item.ParentPartNo));
        document.ComponentCount = document.Items
            .SelectMany(GetAllItems)
            .Count(item => !string.IsNullOrWhiteSpace(item.ParentPartNo));

        string temporaryPath = partMasterPath + ".tmp";
        string json = JsonSerializer.Serialize(document, JsonOptions);
        File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
        File.Move(temporaryPath, partMasterPath, true);
    }

    private static void AddToDocument(WxpdaPartMasterDocument document, WxpdaPartMasterItem item)
    {
        if (FindItem(document.Items, item.JhsPartNo ?? item.CustomerMaterialNo) != null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(item.ParentPartNo))
        {
            WxpdaPartMasterItem? parent = FindItem(document.Items, item.ParentPartNo);
            if (parent != null)
            {
                parent.Children ??= new List<WxpdaPartMasterItem>();
                parent.Children.Add(item);
                return;
            }
        }

        document.Items.Add(item);
    }

    private static WxpdaPartMasterItem? FindItem(
        IEnumerable<WxpdaPartMasterItem> items,
        string? partNo)
    {
        if (string.IsNullOrWhiteSpace(partNo))
        {
            return null;
        }

        foreach (WxpdaPartMasterItem item in items)
        {
            if (string.Equals(item.JhsPartNo, partNo, StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.CustomerMaterialNo, partNo, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }

            WxpdaPartMasterItem? child = FindItem(item.Children ?? new List<WxpdaPartMasterItem>(), partNo);
            if (child != null)
            {
                return child;
            }
        }

        return null;
    }

    private static IEnumerable<WxpdaPartMasterItem> GetAllItems(WxpdaPartMasterItem item)
    {
        yield return item;
        foreach (WxpdaPartMasterItem child in item.Children ?? new List<WxpdaPartMasterItem>())
        {
            foreach (WxpdaPartMasterItem nested in GetAllItems(child))
            {
                yield return nested;
            }
        }
    }
}

internal sealed class WxpdaPartMasterLookupResult
{
    private WxpdaPartMasterLookupResult(bool found, WxpdaPartMasterItem? item, string source)
    {
        Found = found;
        Item = item;
        Source = source;
    }

    public bool Found { get; }
    public WxpdaPartMasterItem? Item { get; }
    public string Source { get; }

    public static WxpdaPartMasterLookupResult CreateFound(WxpdaPartMasterItem item, string source)
    {
        return new WxpdaPartMasterLookupResult(true, item, source);
    }

    public static WxpdaPartMasterLookupResult NotFound()
    {
        return new WxpdaPartMasterLookupResult(false, null, string.Empty);
    }
}

internal sealed class WxpdaSettings
{
    public WxpdaPartMasterApiSettings PartMasterApi { get; set; } = new();
    public WxpdaFailureApiSettings FailureApi { get; set; } = new();
    public WxpdaScanApiSettings ScanApi { get; set; } = new();
}

internal sealed class WxpdaPartMasterApiSettings
{
    public string BaseUrl { get; set; } = "http://localhost";
    public string Path { get; set; } = "/XHS/api/partmaster/PartMaster.asmx/GetPartMasterInfo";
    public string CustomerAbbr { get; set; } = "FZXHS";
}

internal sealed class WxpdaFailureApiSettings
{
    public string BaseUrl { get; set; } = "http://localhost";
    public string Path { get; set; } = "/XHS/api/scan/LabelBindingFailure.asmx/SaveFailure";
    public string OperatorName { get; set; } = "admin";
    public string DeviceInfo { get; set; } = "WXPDA";
    public string? ClientIp { get; set; }
}

internal sealed class WxpdaScanApiSettings
{
    public string BaseUrl { get; set; } = "http://localhost";
    public string Path { get; set; } = "/XHS/api/scan/LabelBindingScan.asmx/SaveScan";
    public string OperatorName { get; set; } = "admin";
    public string DeviceInfo { get; set; } = "WXPDA";
    public string? ClientIp { get; set; }
}

internal sealed class WxpdaPartMasterDocument
{
    public string? Name { get; set; }
    public int Version { get; set; }
    public string? Source { get; set; }
    public string? Description { get; set; }
    public int RootCount { get; set; }
    public int ComponentCount { get; set; }
    public List<WxpdaPartMasterItem> Items { get; set; } = new();
}

internal sealed class WxpdaPartMasterItem
{
    public int? PartMasterId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CustomerAbbr { get; set; }
    public string? JhsPartNo { get; set; }
    public string? CustomerMaterialNo { get; set; }
    public string? ParentPartNo { get; set; }
    public string? MaterialName { get; set; }
    public string? TracePartCode { get; set; }
    public string? TraceGroupNo { get; set; }
    public string? BatchCode { get; set; }
    public string? Remark { get; set; }
    public string? LabelInfo { get; set; }
    public string? BushingSupplierText { get; set; }
    public int? SortOrder { get; set; }
    public string? ErpPartNo { get; set; }
    public int? ComponentQuantity { get; set; }
    public List<WxpdaPartMasterItem> Children { get; set; } = new();
}
