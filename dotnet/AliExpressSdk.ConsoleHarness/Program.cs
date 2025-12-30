using System.Text.Json;
using System.Text;
using AliExpressSdk.Clients;
using Iop.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using JsonException = System.Text.Json.JsonException;
using JsonSerializer = System.Text.Json.JsonSerializer;

const string authorizationUrl = "https://api-sg.aliexpress.com/oauth/authorize?response_type=code&force_auth=true&redirect_uri=https://shop.kung-fu-co.za/ali-express/callback&client_id=524166";
const string payloadDirectory = "PayloadExamples";
const string authBaseUrl = "https://api-sg.aliexpress.com/rest";
const string authOutputFile = "PayloadExamples/auth.txt";

var projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
var payloadDirectoryPath = Path.Combine(projectRoot, payloadDirectory);
var authFilePath = Path.Combine(projectRoot, authOutputFile);

var endpoints = new[]
{
    new ApiSample("Text Search", "aliexpress.ds.text.search", "text-search.json"),
    new ApiSample("Image Search V2", "aliexpress.ds.image.searchV2", "image-search.json"),
    new ApiSample("Product Get", "aliexpress.ds.product.get", "product-get.json"),
    new ApiSample("Freight Query", "aliexpress.ds.freight.query", "freight-query.json")
};

using var host = BuildHost();
var configuration = host.Services.GetRequiredService<IConfiguration>();

var credentials = ReadConfiguration(configuration);
if (credentials == null)
{
    Console.Error.WriteLine("Required AliExpress configuration is missing.");
    Console.Error.WriteLine("Populate appsettings.json or set AE_APP_KEY, AE_APP_SECRET, and AE_SESSION before running the harness.");
    Environment.ExitCode = 1;
    return;
}

if (!Directory.Exists(payloadDirectoryPath))
{
    Console.Error.WriteLine($"Payload template directory not found: {payloadDirectoryPath}");
    Environment.ExitCode = 1;
    return;
}

await EnsureAuthTokensAsync(credentials, authFilePath).ConfigureAwait(false);

var sample = PromptForApiSample(endpoints);
if (sample == null)
{
    Console.WriteLine("No endpoint selected. Exiting.");
    return;
}

var payloadPath = Path.Combine(payloadDirectoryPath, sample.PayloadFile);
var payloadParameters = await LoadPayloadAsync(payloadPath);
if (payloadParameters == null)
{
    Console.Error.WriteLine($"Payload file '{sample.PayloadFile}' is missing or invalid.");
    return;
}

var additionalParameters = PromptForAdditionalParameters();
foreach (var kvp in additionalParameters)
{
    payloadParameters[kvp.Key] = kvp.Value;
}

var endpointRequest = new IopRequest();
foreach (var keyValuePair in additionalParameters)
{
    endpointRequest.AddApiParameter(keyValuePair.Key, keyValuePair.Value);
}
endpointRequest.SetApiName("/auth/token/refresh");
IIopClient systemClient = new IopClient("https://api-sg.aliexpress.com/rest", credentials.Value.AppKey, credentials.Value.AppSecret);
// IopResponse Execute(IopRequest request, string accessToken, DateTime timestamp, GopProtocolEnum protocol);


static async Task<Dictionary<string, string>?> LoadPayloadAsync(string payloadPath)
{
    if (!File.Exists(payloadPath))
    {
        Console.Error.WriteLine($"Payload file not found: {payloadPath}");
        return null;
    }

    try
    {
        await using var stream = File.OpenRead(payloadPath);
        var payload = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream);
        return payload ?? new Dictionary<string, string>(StringComparer.Ordinal);
    }
    catch (JsonException ex)
    {
        Console.Error.WriteLine($"Invalid JSON payload ({payloadPath}): {ex.Message}");
        return null;
    }
}

static Dictionary<string, string> PromptForAdditionalParameters()
{
    var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
    Console.WriteLine();
    Console.WriteLine("Enter additional key=value pairs (empty line to finish):");
    while (true)
    {
        Console.Write("> ");
        var line = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(line))
        {
            break;
        }

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0 || separatorIndex == line.Length - 1)
        {
            Console.WriteLine("Format must be key=value. Try again.");
            continue;
        }

        var key = line[..separatorIndex];
        var value = line[(separatorIndex + 1)..];
        parameters[key] = value;
    }

    return parameters;
}

static ApiSample? PromptForApiSample(ApiSample[] samples)
{
    Console.WriteLine();
    Console.WriteLine("Select an API sample to run:");
    for (var i = 0; i < samples.Length; i++)
    {
        Console.WriteLine($"  {i + 1}. {samples[i].DisplayName} ({samples[i].Method})");
    }
    Console.WriteLine("  0. Exit");

    while (true)
    {
        Console.Write("Choice: ");
        var input = Console.ReadLine();
        if (int.TryParse(input, out var choice))
        {
            if (choice == 0)
            {
                return null;
            }

            if (choice >= 1 && choice <= samples.Length)
            {
                return samples[choice - 1];
            }
        }

        Console.WriteLine("Invalid choice, try again.");
    }
}

static async Task EnsureAuthTokensAsync((string AppKey, string AppSecret, string Session)? credentials, string authFilePath)
{
    Console.WriteLine();
    Console.WriteLine("AliExpress Authorization");
    Console.WriteLine("Open the URL below, sign in, and capture the `code` query parameter:");
    Console.WriteLine(authorizationUrl);

    string? code;
    do
    {
        Console.Write("Authorization code (or type 'skip' to continue without updating tokens): ");
        code = Console.ReadLine();
        if (string.Equals(code, "skip", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Auth token refresh skipped.");
            return;
        }
    }
    while (string.IsNullOrWhiteSpace(code));

    
    var appkey = credentials.Value.AppKey;
    var appSecret = credentials.Value.AppSecret;
    var url = "https://api-sg.aliexpress.com/rest";

    IIopClient client = new IopClient(url, appkey, appSecret);
    IopRequest request = new IopRequest();
    request.SetApiName("/auth/token/security/create");
    request.AddApiParameter("code",code);
    request.AddApiParameter("uuid", "uuid");
    IopResponse response = client.Execute(request,GopProtocolEnum.GOP);
    Console.WriteLine(response.IsError());
    Console.WriteLine(response.Body);

    if (!response.IsError() || response.Body is null)
    {
        Console.Error.WriteLine("Failed to generate access token.");
        if (!string.IsNullOrWhiteSpace(response.Message))
        {
            Console.Error.WriteLine(response.Message);
        }
        return;
    }

    var jsonElement = JsonConvert.DeserializeObject<JsonElement>(response.Body);
    var accessToken = jsonElement.TryGetProperty("access_token", out var accessTokenElement)
        ? accessTokenElement.GetString()
        : null;
    var refreshToken = jsonElement.TryGetProperty("refresh_token", out var refreshTokenElement)
        ? refreshTokenElement.GetString()
        : null;

    Console.WriteLine($"Access Token: {accessToken}");
    Console.WriteLine($"Refresh Token: {refreshToken}");

    var refreshClient = new IopClient(url, appkey, appSecret);
    var refreshRequest = new IopRequest();
    refreshRequest.SetApiName("/auth/token/refresh");
    
    refreshRequest.AddApiParameter("refresh_token", refreshToken);
    
    var refreshResponse = refreshClient.Execute(refreshRequest, GopProtocolEnum.GOP);
    
    
    if (!refreshResponse.IsError() || refreshResponse.Body is null)
    {
        Console.Error.WriteLine("Failed to refresh token.");
        if (!string.IsNullOrWhiteSpace(refreshResponse.Message))
        {
            Console.Error.WriteLine(refreshResponse.Message);
        }
        return;
    }

    Directory.CreateDirectory(Path.GetDirectoryName(authFilePath)!);

    var builder = new StringBuilder();
    builder.AppendLine($"Access Token: {accessToken}");
    builder.AppendLine($"Refresh Token: {refreshToken}");
    builder.AppendLine();
    builder.AppendLine("Refresh Response:");
    builder.AppendLine(refreshResponse.Body);

    await File.WriteAllTextAsync(authFilePath, builder.ToString());

    Console.WriteLine();
    Console.WriteLine($"Tokens saved to {authFilePath}");
}

static (string AppKey, string AppSecret, string Session)? ReadConfiguration(IConfiguration configuration)
{
    var section = configuration.GetSection("AliExpress");
    var appKey = section["AppKey"];
    var appSecret = section["AppSecret"];
    var session = section["Session"];

    appKey = string.IsNullOrWhiteSpace(appKey) ? Environment.GetEnvironmentVariable("AE_APP_KEY") : appKey;
    appSecret = string.IsNullOrWhiteSpace(appSecret) ? Environment.GetEnvironmentVariable("AE_APP_SECRET") : appSecret;
    session = string.IsNullOrWhiteSpace(session) ? Environment.GetEnvironmentVariable("AE_SESSION") : session;

    if (string.IsNullOrWhiteSpace(appKey) || string.IsNullOrWhiteSpace(appSecret) || string.IsNullOrWhiteSpace(session))
    {
        return null;
    }

    return (appKey, appSecret, session);
}

static IHost BuildHost()
{
    var builder = Host.CreateApplicationBuilder([]);

    builder.Configuration.Sources.Clear();
    builder.Configuration
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
        .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: false)
        .AddEnvironmentVariables();

    return builder.Build();
}

internal record ApiSample(string DisplayName, string Method, string PayloadFile);