using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AliExpressSdk.Models;

namespace AliExpressSdk.Clients;

public class AeBaseClient(string appKey, string appSecret, string session, HttpClient? httpClient = null)
{
    private readonly HttpClient _httpClient = httpClient ?? new HttpClient();
    private string AppKey { get; } = appKey;
    private string AppSecret { get; } = appSecret;
    private string Session { get; } = session;

    private const string TopApiUrl = "https://api-sg.aliexpress.com/sync";
    private const string OpApiUrl = "https://api-sg.aliexpress.com/";
    private const string SignMethod = "sha256";

    protected string Sign(IDictionary<string, string> parameters)
    {
        var p = new Dictionary<string, string>(parameters);
        var baseString = string.Empty;
        if (p.TryGetValue("method", out var method) && method.Contains('/'))
        {
            baseString = method;
            p.Remove("method");
        }

        baseString = p
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .OrderBy(kv => kv.Key)
            .Aggregate(baseString, (current, kv) => current + kv.Key + kv.Value);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(AppSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(baseString));
        return string.Concat(hash.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));
    }

    private static string Assemble(IDictionary<string, string> parameters)
    {
        var p = new Dictionary<string, string>(parameters);
        var baseUrl = p["method"].Contains('/') ? $"{OpApiUrl}{p["method"]}" : TopApiUrl;
        if (p["method"].Contains('/'))
        {
            p.Remove("method");
        }

        var query = string.Join("&", p
            .Where(kv => string.IsNullOrWhiteSpace(kv.Value))
            .OrderBy(kv => kv.Key)
            .Select((kv, idx) =>
            {
                var prefix = idx == 0 ? "?" : "&";
                return prefix + Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value);
            }));

        return baseUrl + query;
    }

    private async Task<Result<JsonElement?>> Call(IDictionary<string, string> parameters)
    {
        var url = Assemble(parameters);
        try
        {
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                return new Result<JsonElement?> { Ok = false, Message = $"HTTP Error: {(int)response.StatusCode} {response.ReasonPhrase}" };
            }
            var content = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;
            if (root.TryGetProperty("error_response", out var error))
            {
                return new Result<JsonElement?>
                {
                    Ok = false,
                    Message = "Bad request",
                    ErrorResponse = error,
                    RequestId = error.GetProperty("request_id").GetString()
                };
            }
            return new Result<JsonElement?> { Ok = true, Data = root };
        }
        catch (Exception ex)
        {
            return new Result<JsonElement?> { Ok = false, Message = ex.Message };
        }
    }

    protected async Task<Result<JsonElement?>> Execute(string method, IDictionary<string, string> parameters)
    {
        parameters.Add("method", method);
        parameters.Add("session", Session);
        parameters.Add("app_key", AppKey);
        parameters.Add("simplify", "true");
        parameters.Add("sign_method", SignMethod);
        parameters.Add("timestamp",
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
        parameters.Add("sign", Sign(parameters));
        return await Call(parameters);
    }

    public Task<Result<JsonElement?>> CallApiDirectly(string method, IDictionary<string, string> parameters)
    {
        if (string.IsNullOrWhiteSpace(method))
        {
            return Task.FromResult(new Result<JsonElement?> { Ok = false, Message = "Method parameter is required" });
        }
        var p = new Dictionary<string, string>(parameters)
        {
            ["method"] = method,
            ["session"] = Session,
            ["app_key"] = AppKey,
            ["simplify"] = "true",
            ["sign_method"] = SignMethod,
            ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)
        };
        p["sign"] = Sign(p);
        return Call(p);
    }
}
